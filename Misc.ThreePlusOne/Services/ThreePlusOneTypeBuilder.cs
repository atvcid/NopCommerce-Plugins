using System.Reflection;
using System.Reflection.Emit;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Misc.ThreePlusOne.Services;

/// <summary>
/// 2.10.0: vytvoří za běhu potomka právě registrovaného výpočtu objednávky
/// (OrderTotalCalculationService z jádra nebo jeho potomek z jiného pluginu, např. Hierix)
/// a do něj přidá akci 3+1. Dřív plugin výpočet nahrazoval vlastní třídou, takže se s jiným
/// pluginem, který dělá totéž, přetahoval a fungoval vždy jen jeden z nich
/// (varování „IOrderTotalCalculationService byla přepsána v těchto sestavách“).
/// Teď se volá nejdřív výpočet druhého pluginu (base) a 3+1 se přidá k jeho výsledku.
/// </summary>
public static class ThreePlusOneTypeBuilder
{
    private static readonly Dictionary<Type, Type> _cache = new();
    private static readonly object _lock = new();

    public static Type Build(Type baseType)
    {
        lock (_lock)
        {
            if (_cache.TryGetValue(baseType, out var cached))
                return cached;

            if (baseType.IsSealed || !baseType.IsPublic && !baseType.IsNestedPublic)
                throw new InvalidOperationException($"Typ {baseType.FullName} nejde rozšířit.");

            var asm = AssemblyBuilder.DefineDynamicAssembly(
                new AssemblyName("Nop.Plugin.Misc.ThreePlusOne.Runtime." + baseType.Name), AssemblyBuilderAccess.Run);
            var module = asm.DefineDynamicModule("Main");
            var tb = module.DefineType("Nop.Plugin.Misc.ThreePlusOne.Runtime." + baseType.Name + "WithThreePlusOne",
                TypeAttributes.Public | TypeAttributes.Class | TypeAttributes.BeforeFieldInit, baseType);

            //konstruktor se stejnými parametry jako u předka (DI je doplní)
            var baseCtor = baseType.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .OrderByDescending(c => c.GetParameters().Length).First();
            var ctorParams = baseCtor.GetParameters().Select(p => p.ParameterType).ToArray();
            var cb = tb.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, ctorParams);
            var il = cb.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            for (var i = 1; i <= ctorParams.Length; i++)
                il.Emit(OpCodes.Ldarg, (short)i);
            il.Emit(OpCodes.Call, baseCtor);
            il.Emit(OpCodes.Ret);

            OverrideWithHook(tb, baseType, "GetOrderSubtotalDiscountAsync",
                new[] { typeof(Customer), typeof(decimal) },
                typeof(ThreePlusOneHooks).GetMethod(nameof(ThreePlusOneHooks.SubtotalDiscountAsync))!,
                passSelf: false, passArgs: true);

            OverrideWithHook(tb, baseType, "GetShoppingCartTotalAsync",
                new[] { typeof(IList<ShoppingCartItem>), typeof(bool?), typeof(bool) },
                typeof(ThreePlusOneHooks).GetMethod(nameof(ThreePlusOneHooks.ShoppingCartTotalAsync))!,
                passSelf: true, passArgs: true);

            var type = tb.CreateType()!;
            _cache[baseType] = type;
            return type;
        }
    }

    /// <summary>
    /// override M(args) => Hook([this,] base.M(args) [, args])
    /// </summary>
    private static void OverrideWithHook(TypeBuilder tb, Type baseType, string name, Type[] paramTypes,
        MethodInfo hook, bool passSelf, bool passArgs)
    {
        var baseMethod = baseType.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, paramTypes, null) ?? throw new InvalidOperationException($"Metoda {name} nenalezena.");
        if (!baseMethod.IsVirtual || baseMethod.IsFinal)
            throw new InvalidOperationException($"Metodu {name} nejde přepsat.");
        if (baseMethod.ReturnType != hook.ReturnType)
            throw new InvalidOperationException($"Metoda {name} má jiný návratový typ.");

        var attrs = (baseMethod.Attributes & MethodAttributes.MemberAccessMask)
                    | MethodAttributes.Virtual | MethodAttributes.HideBySig;
        var mb = tb.DefineMethod(name, attrs, baseMethod.ReturnType, paramTypes);
        var il = mb.GetILGenerator();

        if (passSelf)
            il.Emit(OpCodes.Ldarg_0);

        il.Emit(OpCodes.Ldarg_0);
        for (var i = 1; i <= paramTypes.Length; i++)
            il.Emit(OpCodes.Ldarg, (short)i);
        il.Emit(OpCodes.Call, baseMethod);

        if (passArgs)
            for (var i = 1; i <= paramTypes.Length; i++)
                il.Emit(OpCodes.Ldarg, (short)i);

        il.Emit(OpCodes.Call, hook);
        il.Emit(OpCodes.Ret);
        tb.DefineMethodOverride(mb, baseMethod);
    }
}

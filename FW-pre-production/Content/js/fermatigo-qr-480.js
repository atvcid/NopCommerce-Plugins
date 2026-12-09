/*!
 * CarouselOne QR: malý generátor QR kódů bez cizích knihoven a služeb.
 * Byte mód (UTF-8), úroveň opravy M nebo H (H snese logo uprostřed), verze 1–20, automatická maska.
 * Odkaz se nikam neposílá, QR se kreslí přímo v prohlížeči.
 *
 *   var m = CarouselOneQR.matrix('https://…', 'H');   // pole řádků s 0/1
 *   CarouselOneQR.toCanvas('https://…', canvas, { size: 640, ecl: 'H', logo: img });
 *
 * (c) Tom Tomčo, GPL-2.0-or-later
 */
(function (global) {
    'use strict';

    // Úroveň M: [EC kódových slov na blok, bloky sk. 1, data v bloku sk. 1, bloky sk. 2, data v bloku sk. 2]
    var EC_M = [null,
        [10, 1, 16, 0, 0], [16, 1, 28, 0, 0], [26, 1, 44, 0, 0], [18, 2, 32, 0, 0], [24, 2, 43, 0, 0],
        [16, 4, 27, 0, 0], [18, 4, 31, 0, 0], [22, 2, 38, 2, 39], [22, 3, 36, 2, 37], [26, 4, 43, 1, 44],
        [30, 1, 50, 4, 51], [22, 6, 36, 2, 37], [22, 8, 37, 1, 38], [24, 4, 40, 5, 41], [24, 5, 41, 5, 42],
        [28, 7, 45, 3, 46], [28, 10, 46, 1, 47], [26, 9, 43, 4, 44], [26, 3, 44, 11, 45], [26, 3, 41, 13, 42]
    ];
    // Úroveň H (30 % opravy, kvůli logu uprostřed), stejný formát
    var EC_H = [null,
        [17, 1, 9, 0, 0], [28, 1, 16, 0, 0], [22, 2, 13, 0, 0], [16, 4, 9, 0, 0], [22, 2, 11, 2, 12],
        [28, 4, 15, 0, 0], [26, 4, 13, 1, 14], [26, 4, 14, 2, 15], [24, 4, 12, 4, 13], [28, 6, 15, 2, 16],
        [24, 3, 12, 8, 13], [28, 7, 14, 4, 15], [22, 12, 11, 4, 12], [24, 11, 12, 5, 13], [24, 11, 12, 7, 13],
        [30, 3, 15, 13, 16], [28, 2, 14, 17, 15], [28, 2, 14, 19, 15], [26, 9, 13, 16, 14], [28, 15, 15, 10, 16]
    ];
    var LEVELS = { M: { table: EC_M, bits: 0 }, H: { table: EC_H, bits: 2 } };
    var ALIGN = [null, [], [6, 18], [6, 22], [6, 26], [6, 30], [6, 34], [6, 22, 38], [6, 24, 42], [6, 26, 46],
        [6, 28, 50], [6, 30, 54], [6, 32, 58], [6, 34, 62], [6, 26, 46, 66], [6, 26, 48, 70], [6, 26, 50, 74],
        [6, 30, 54, 78], [6, 30, 56, 82], [6, 30, 58, 86], [6, 34, 62, 90]];

    /* ---------- Galoisovo těleso GF(256) a Reed-Solomon ---------- */
    var EXP = new Array(512), LOG = new Array(256);
    (function () {
        var x = 1;
        for (var i = 0; i < 255; i++) { EXP[i] = x; LOG[x] = i; x <<= 1; if (x & 0x100) x ^= 0x11d; }
        for (i = 255; i < 512; i++) EXP[i] = EXP[i - 255];
    })();
    function gmul(a, b) { return a && b ? EXP[LOG[a] + LOG[b]] : 0; }

    function rsGenerator(n) {
        var g = [1];
        for (var i = 0; i < n; i++) {
            var next = new Array(g.length + 1).fill(0);
            for (var j = 0; j < g.length; j++) {
                next[j] ^= g[j];
                next[j + 1] ^= gmul(g[j], EXP[i]);
            }
            g = next;
        }
        return g;
    }
    function rsRemainder(data, n) {
        var gen = rsGenerator(n), res = new Array(n).fill(0);
        for (var i = 0; i < data.length; i++) {
            var f = data[i] ^ res[0];
            res.shift(); res.push(0);
            for (var j = 0; j < n; j++) res[j] ^= gmul(gen[j + 1], f);
        }
        return res;
    }

    function utf8(str) {
        var out = [], s = unescape(encodeURIComponent(String(str)));
        for (var i = 0; i < s.length; i++) out.push(s.charCodeAt(i));
        return out;
    }

    /* ---------- Data + opravné kódy ---------- */
    function dataCapacity(v, T) { var e = T[v]; return e[1] * e[2] + e[3] * e[4]; }

    function buildCodewords(bytes, v, T) {
        var e = T[v], cap = dataCapacity(v, T), bits = [];
        function put(val, len) { for (var i = len - 1; i >= 0; i--) bits.push((val >>> i) & 1); }
        put(4, 4);                              // byte mód
        put(bytes.length, v < 10 ? 8 : 16);     // počet bajtů
        bytes.forEach(function (b) { put(b, 8); });
        put(0, Math.min(4, cap * 8 - bits.length)); // terminátor
        while (bits.length % 8) bits.push(0);
        var data = [];
        for (var i = 0; i < bits.length; i += 8) {
            var b = 0;
            for (var k = 0; k < 8; k++) b = (b << 1) | bits[i + k];
            data.push(b);
        }
        for (var pad = 0; data.length < cap; pad++) data.push(pad % 2 ? 0x11 : 0xec);

        // Rozdělit do bloků, ke každému opravné kódy, pak prokládat.
        var blocks = [], ecBlocks = [], pos = 0;
        for (var g = 0; g < 2; g++) {
            var count = e[1 + g * 2], size = e[2 + g * 2];
            for (var c = 0; c < count; c++) {
                var blk = data.slice(pos, pos + size); pos += size;
                blocks.push(blk); ecBlocks.push(rsRemainder(blk, e[0]));
            }
        }
        var out = [], maxLen = Math.max(e[2], e[4]);
        for (i = 0; i < maxLen; i++) blocks.forEach(function (b) { if (i < b.length) out.push(b[i]); });
        for (i = 0; i < e[0]; i++) ecBlocks.forEach(function (b) { out.push(b[i]); });
        return out;
    }

    /* ---------- Matice ---------- */
    function makeMatrix(v, codewords, mask, eclBits) {
        var n = v * 4 + 17, m = [], fn = [], r, c, i;
        for (r = 0; r < n; r++) { m.push(new Array(n).fill(0)); fn.push(new Array(n).fill(false)); }
        function set(rr, cc, val) { m[rr][cc] = val ? 1 : 0; fn[rr][cc] = true; }

        function finder(r0, c0) {
            for (var dr = -1; dr <= 7; dr++) for (var dc = -1; dc <= 7; dc++) {
                var rr = r0 + dr, cc = c0 + dc;
                if (rr < 0 || cc < 0 || rr >= n || cc >= n) continue;
                var on = dr >= 0 && dr <= 6 && dc >= 0 && dc <= 6 &&
                    (dr === 0 || dr === 6 || dc === 0 || dc === 6 || (dr >= 2 && dr <= 4 && dc >= 2 && dc <= 4));
                set(rr, cc, on);
            }
        }
        finder(0, 0); finder(0, n - 7); finder(n - 7, 0);
        for (i = 8; i < n - 8; i++) { set(6, i, i % 2 === 0); set(i, 6, i % 2 === 0); }

        var al = ALIGN[v], last = al.length - 1;
        al.forEach(function (ar, ai) {
            al.forEach(function (ac, aj) {
                // tři rohy překrývá vyhledávací vzor
                if ((ai === 0 && aj === 0) || (ai === 0 && aj === last) || (ai === last && aj === 0)) return;
                for (var dr = -2; dr <= 2; dr++) for (var dc = -2; dc <= 2; dc++)
                    set(ar + dr, ac + dc, Math.max(Math.abs(dr), Math.abs(dc)) !== 1);
            });
        });

        // Rezervace míst pro formát a verzi (zapíšou se na konci)
        for (i = 0; i < 9; i++) { fn[8][i] = fn[i][8] = true; }
        for (i = 0; i < 8; i++) { fn[8][n - 1 - i] = fn[n - 1 - i][8] = true; }
        set(n - 8, 8, 1); // tmavý modul
        if (v >= 7) for (i = 0; i < 18; i++) {
            fn[Math.floor(i / 3)][n - 11 + i % 3] = true;
            fn[n - 11 + i % 3][Math.floor(i / 3)] = true;
        }

        // Data cik-cak zdola nahoru po dvojsloupcích
        var bitIdx = 0, total = codewords.length * 8, up = true;
        for (c = n - 1; c >= 1; c -= 2) {
            if (c === 6) c = 5;
            for (var k = 0; k < n; k++) {
                r = up ? n - 1 - k : k;
                for (var j = 0; j < 2; j++) {
                    var cc2 = c - j;
                    if (fn[r][cc2]) continue;
                    var bit = 0;
                    if (bitIdx < total) bit = (codewords[bitIdx >>> 3] >>> (7 - (bitIdx & 7))) & 1;
                    bitIdx++;
                    if (maskBit(mask, r, cc2)) bit ^= 1;
                    m[r][cc2] = bit;
                }
            }
            up = !up;
        }

        // Formát: úroveň (M = 00, H = 10), BCH(15,5), XOR maska 0x5412
        var fmt = (eclBits << 3) | mask, rem = fmt;
        for (i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >>> 9) * 0x537);
        var fbits = ((fmt << 10) | rem) ^ 0x5412;
        function fb(idx) { return (fbits >>> idx) & 1; }
        // m[řádek][sloupec]: první kopie ve sloupci 8 shora a v řádku 8 zprava doleva,
        // druhá kopie v řádku 8 zprava a ve sloupci 8 zdola.
        for (i = 0; i <= 5; i++) m[i][8] = fb(i);
        m[7][8] = fb(6); m[8][8] = fb(7); m[8][7] = fb(8);
        for (i = 9; i < 15; i++) m[8][14 - i] = fb(i);
        for (i = 0; i < 8; i++) m[8][n - 1 - i] = fb(i);
        for (i = 8; i < 15; i++) m[n - 15 + i][8] = fb(i);
        m[n - 8][8] = 1;

        if (v >= 7) {
            var vrem = v;
            for (i = 0; i < 12; i++) vrem = (vrem << 1) ^ ((vrem >>> 11) * 0x1f25);
            var vbits = (v << 12) | vrem;
            for (i = 0; i < 18; i++) {
                var bv = (vbits >>> i) & 1, a = n - 11 + i % 3, b = Math.floor(i / 3);
                m[b][a] = bv; m[a][b] = bv;
            }
        }
        return m;
    }

    function maskBit(mask, r, c) {
        switch (mask) {
            case 0: return (r + c) % 2 === 0;
            case 1: return r % 2 === 0;
            case 2: return c % 3 === 0;
            case 3: return (r + c) % 3 === 0;
            case 4: return (Math.floor(r / 2) + Math.floor(c / 3)) % 2 === 0;
            case 5: return (r * c) % 2 + (r * c) % 3 === 0;
            case 6: return ((r * c) % 2 + (r * c) % 3) % 2 === 0;
            default: return ((r + c) % 2 + (r * c) % 3) % 2 === 0;
        }
    }

    /* ---------- Penalizace pro výběr masky ---------- */
    function penalty(m) {
        var n = m.length, p = 0, r, c, dark = 0;
        function runs(get) {
            for (var a = 0; a < n; a++) {
                var len = 1;
                for (var b = 1; b < n; b++) {
                    if (get(a, b) === get(a, b - 1)) len++;
                    else { if (len >= 5) p += len - 2; len = 1; }
                }
                if (len >= 5) p += len - 2;
            }
        }
        runs(function (a, b) { return m[a][b]; });
        runs(function (a, b) { return m[b][a]; });
        for (r = 0; r < n - 1; r++) for (c = 0; c < n - 1; c++) {
            var x = m[r][c];
            if (x === m[r][c + 1] && x === m[r + 1][c] && x === m[r + 1][c + 1]) p += 3;
        }
        var pat1 = [1, 0, 1, 1, 1, 0, 1, 0, 0, 0, 0], pat2 = [0, 0, 0, 0, 1, 0, 1, 1, 1, 0, 1];
        function match(get, a, b, pat) { for (var k = 0; k < 11; k++) if (get(a, b + k) !== pat[k]) return false; return true; }
        var gr = function (a, b) { return m[a][b]; }, gc = function (a, b) { return m[b][a]; };
        for (r = 0; r < n; r++) for (c = 0; c <= n - 11; c++) {
            if (match(gr, r, c, pat1) || match(gr, r, c, pat2)) p += 40;
            if (match(gc, r, c, pat1) || match(gc, r, c, pat2)) p += 40;
        }
        for (r = 0; r < n; r++) for (c = 0; c < n; c++) dark += m[r][c];
        p += Math.floor(Math.abs(dark * 20 - n * n * 10) / (n * n)) * 10;
        return p;
    }

    function matrix(text, ecl) {
        var L = LEVELS[ecl] || LEVELS.M, T = L.table, bytes = utf8(text), v;
        for (v = 1; v <= 20; v++) {
            var header = 4 + (v < 10 ? 8 : 16);
            if (header + bytes.length * 8 <= dataCapacity(v, T) * 8) break;
        }
        if (v > 20) {
            if (L !== LEVELS.M) return matrix(text, 'M'); // dlouhý odkaz: radši M bez loga než nic
            throw new Error('CarouselOneQR: text je na QR kód příliš dlouhý');
        }
        var cw = buildCodewords(bytes, v, T), best = null, bestP = Infinity;
        for (var mask = 0; mask < 8; mask++) {
            var mm = makeMatrix(v, cw, mask, L.bits), pp = penalty(mm);
            if (pp < bestP) { bestP = pp; best = mm; }
        }
        best.ecl = L === LEVELS.H ? 'H' : 'M';
        return best;
    }

    /**
     * Nakreslí QR do canvasu. opts: size (px), scale, margin (moduly), dark, light,
     * ecl ('M' | 'H'), logo (načtený <img>; kreslí se jen při úrovni H, zabírá ~22 % šířky).
     */
    function toCanvas(text, canvas, opts) {
        opts = opts || {};
        var m = matrix(text, opts.logo ? 'H' : (opts.ecl || 'M')), margin = opts.margin == null ? 4 : opts.margin;
        var size = m.length + margin * 2, scale = opts.scale || Math.max(1, Math.floor((opts.size || 320) / size));
        canvas.width = canvas.height = size * scale;
        var ctx = canvas.getContext('2d');
        ctx.fillStyle = opts.light || '#ffffff';
        ctx.fillRect(0, 0, canvas.width, canvas.height);
        ctx.fillStyle = opts.dark || '#000000';
        for (var r = 0; r < m.length; r++) for (var c = 0; c < m.length; c++)
            if (m[r][c]) ctx.fillRect((c + margin) * scale, (r + margin) * scale, scale, scale);
        if (opts.logo && m.ecl === 'H') {
            var qrPx = m.length * scale, box = Math.round(qrPx * 0.24), pad = Math.round(box * 0.1);
            var x = Math.round((canvas.width - box) / 2), y = Math.round((canvas.height - box) / 2);
            ctx.fillStyle = opts.light || '#ffffff';
            roundRect(ctx, x, y, box, box, Math.round(box * 0.22));
            ctx.fill();
            var iw = opts.logo.naturalWidth || opts.logo.width, ih = opts.logo.naturalHeight || opts.logo.height;
            var k = Math.min((box - pad * 2) / iw, (box - pad * 2) / ih), dw = iw * k, dh = ih * k;
            ctx.drawImage(opts.logo, x + (box - dw) / 2, y + (box - dh) / 2, dw, dh);
        }
        return canvas;
    }
    function roundRect(ctx, x, y, w, h, r) {
        ctx.beginPath();
        ctx.moveTo(x + r, y);
        ctx.arcTo(x + w, y, x + w, y + h, r);
        ctx.arcTo(x + w, y + h, x, y + h, r);
        ctx.arcTo(x, y + h, x, y, r);
        ctx.arcTo(x, y, x + w, y, r);
        ctx.closePath();
    }

    var api = { matrix: matrix, toCanvas: toCanvas };
    if (typeof module === 'object' && module.exports) module.exports = api;
    global.CarouselOneQR = api;
})(typeof window !== 'undefined' ? window : this);

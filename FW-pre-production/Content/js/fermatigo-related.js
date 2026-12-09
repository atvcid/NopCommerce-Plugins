(function(){
function initRelatedCarousel(){
if(typeof Swiper==='undefined'){setTimeout(initRelatedCarousel,300);return;}
document.querySelectorAll('.related-products-grid, .also-purchased-products-grid, .product-grid.cross-sells').forEach(function(grid){
if(grid.dataset.fmCar)return;
var items=grid.querySelector('.item-grid');
var boxes=Array.from(items.children);
if(boxes.length<2)return;
grid.dataset.fmCar='1';
var sw=document.createElement('div');
var uid='fm-rel-'+Math.random().toString(36).slice(2,8);
sw.className='swiper fm-related-swiper '+uid;
var wrapper=document.createElement('div');
wrapper.className='swiper-wrapper';
boxes.forEach(function(b){var slide=document.createElement('div');slide.className='swiper-slide';slide.appendChild(b);wrapper.appendChild(slide);});
sw.appendChild(wrapper);
var prev=document.createElement('div');prev.className='swiper-button-prev '+uid+'-prev';sw.appendChild(prev);
var next=document.createElement('div');next.className='swiper-button-next '+uid+'-next';sw.appendChild(next);
var pag=document.createElement('div');pag.className='swiper-pagination '+uid+'-pag';sw.appendChild(pag);
items.parentNode.replaceChild(sw,items);
try{
new Swiper('.'+uid,{
slidesPerView:1,
spaceBetween:20,
navigation:{nextEl:'.'+uid+'-next',prevEl:'.'+uid+'-prev'},
pagination:{el:'.'+uid+'-pag',clickable:true},
loop:false,
centerInsufficientSlides:true,
allowTouchMove:true,
grabCursor:true,
threshold:5,
autoplay:{delay:5000,disableOnInteraction:false,pauseOnMouseEnter:true},
breakpoints:{600:{slidesPerView:2},900:{slidesPerView:3},1200:{slidesPerView:4}}
});
}catch(e){console.error('Related Swiper:',e);}
});
}
if(document.readyState==='loading'){document.addEventListener('DOMContentLoaded',initRelatedCarousel);}else{initRelatedCarousel();}
window.addEventListener('load',initRelatedCarousel);
var fmRelT,fmRelRoot=document.querySelector('.products-container')||document.body;
if(window.MutationObserver){new MutationObserver(function(){clearTimeout(fmRelT);fmRelT=setTimeout(initRelatedCarousel,50);}).observe(fmRelRoot,{childList:true,subtree:true});}
})();

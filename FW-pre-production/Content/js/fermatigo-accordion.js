(function(){
var initialized=false;
function getSpecValue(specsBox,labels){
if(!specsBox)return null;
var rows=specsBox.querySelectorAll('tr');
for(var i=0;i<rows.length;i++){
var cells=rows[i].querySelectorAll('td');
if(cells.length>=2){
var name=cells[0].textContent.trim().toLowerCase();
for(var j=0;j<labels.length;j++){
if(name.indexOf(labels[j].toLowerCase())>=0){return cells[1].innerHTML;}
}
}
}
return null;
}
function buildAccordions(){
if(initialized)return;
var page=document.querySelector('.product-details-page');
if(!page)return;
initialized=true;
page.dataset.fmAcc='1';
var specs=page.querySelector('.product-specs-box');
var howToUse=getSpecValue(specs,fwShoda('Fermatigo.Theme.Match.Dosage'));
var ingredients=getSpecValue(specs,fwShoda('Fermatigo.Theme.Match.Ingredients'));
var sections=[];
var fullDesc=page.querySelector('.full-description');
if(fullDesc&&fullDesc.textContent.trim().length>0){sections.push({title:fwT('Fermatigo.Theme.ProductDescription'),node:fullDesc,clone:true});}
if(howToUse){sections.push({title:fwT('Fermatigo.Theme.HowUse'),html:howToUse});}
if(ingredients){sections.push({title:fwT('Fermatigo.Theme.Ingredients'),html:ingredients});}
/* 1.99.5: sekce Specifikace se v harmonice nezobrazuje, původní tabulka zůstává skrytá (Jak používat a Složení jsou samostatné sekce) */
if(specs){
specs.classList.add('fm-original-hidden');
}
/* texty z textových zdrojů Fermatigo.Theme.*; lhůtu podle země zákazníka doplní fermatigo-header-480.js (data-fw-sekce) */
sections.push({sekce:'doruceni',title:fwT('Fermatigo.Theme.DeliveryReturns'),html:'<p>'+fwT('Fermatigo.Theme.Delivery13WorkingDays')+'.</p><p>'+fwT('Fermatigo.Theme.ReturnsWithin14DaysWithout')+'.</p>'});
var wrap=document.createElement('div');
wrap.className='fm-accordions';
sections.forEach(function(sec,i){
var d=document.createElement('details');
d.className='fm-accordion';
if(sec.sekce)d.setAttribute('data-fw-sekce',sec.sekce);
if(i===0)d.open=true;
var s=document.createElement('summary');
s.className='fm-accordion-summary';
s.textContent=sec.title;
d.appendChild(s);
var c=document.createElement('div');
c.className='fm-accordion-content';
if(sec.html){c.innerHTML=sec.html;}
else if(sec.clone){c.appendChild(sec.node.cloneNode(true));sec.node.classList.add('fm-original-hidden');}
else if(sec.node){c.appendChild(sec.node);}
d.appendChild(c);
wrap.appendChild(d);
});
var anchor=page.querySelector('.product-collateral')||page.querySelector('.product-essential');
if(anchor){anchor.parentNode.insertBefore(wrap,anchor.nextSibling);}
}
if(document.readyState==='loading'){document.addEventListener('DOMContentLoaded',buildAccordions);}else{buildAccordions();}
})();

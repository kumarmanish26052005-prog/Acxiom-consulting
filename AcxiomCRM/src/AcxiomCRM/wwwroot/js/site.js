'use strict';
function initializeCrm() {
 const toggle=document.querySelector('.mobile-toggle');
 toggle?.addEventListener('click',()=>{const open=document.querySelector('#sidebar').classList.toggle('open');toggle.setAttribute('aria-expanded',String(open));});
 document.addEventListener('keydown',e=>{if(e.key==='Escape'){document.querySelector('#sidebar')?.classList.remove('open');toggle?.setAttribute('aria-expanded','false');}});
 if(window.jQuery?.validator){
  const $=window.jQuery;
  $.validator.addMethod('businessdate',function(value,element){
   if(!value)return true;const form=element.form;const today=form.dataset.today;if(!today)return true;
   if(element.dataset.dateRule==='opportunity'){const stage=form.querySelector('[name="Input.Stage"]')?.value;if(stage==='Won'||stage==='Lost')return true;}
   if(element.dataset.dateRule==='followup'&&form.dataset.new!=='true'&&form.querySelector('[name="Input.Status"]')?.value!=='Planned')return true;
   return value>=today;
  },'This date cannot be earlier than today.');
  $.validator.addMethod('relatedone',function(value,element){return ['Input.CustomerId','Input.LeadId','Input.OpportunityId'].filter(n=>element.form.querySelector(`[name="${n}"]`)?.value).length===1;},'Select exactly one related customer, lead, or opportunity.');
  $.validator.addMethod('money2',value=>!value||/^\d+(\.\d{1,2})?$/.test(value),'Enter a positive number with at most two decimal places.');
  $.validator.addMethod('passwordclasses',value=>!value||(/[a-z]/.test(value)&&/[A-Z]/.test(value)&&/\d/.test(value)&&/[^a-zA-Z0-9]/.test(value)),'Include uppercase, lowercase, a number, and a symbol.');
  document.querySelectorAll('[data-date-rule]').forEach(el=>$(el).rules('add',{businessdate:true}));
  document.querySelectorAll('input[step="0.01"]').forEach(el=>$(el).rules('add',{money2:true}));
  document.querySelectorAll('input[autocomplete="new-password"]').forEach(el=>{if(!el.name.includes('Confirm'))$(el).rules('add',{passwordclasses:true,minlength:10});});
  const related=document.querySelector('.crm-form [name="Input.OpportunityId"]');if(related){const customer=related.form.querySelector('[name="Input.CustomerId"]');$(customer).rules('add',{relatedone:true});}
  const form=document.querySelector('.crm-form');
  if(form?.dataset.new==='true'){
   const status=form.querySelector('[name="Input.Status"]');if(status){const initial=['New','Planned'].includes(status.value)?status.value:null;if(initial)Array.from(status.options).forEach(o=>o.disabled=o.value!==initial);}
   const stage=form.querySelector('[name="Input.Stage"]');if(stage)Array.from(stage.options).forEach(o=>o.disabled=o.value!=='Qualification');
  }
 }
 const dataElement=document.querySelector('#dashboard-data');if(!dataElement||!window.Chart)return;
 const data=JSON.parse(dataElement.textContent);const colors=['#c2d4a4','#c7badc','#dec792','#b7cdd3','#bdcdae','#dfbfb2'];
 Chart.defaults.font.family='Inter, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif';Chart.defaults.font.size=10;Chart.defaults.color='#a0ad92';Chart.defaults.plugins.legend.labels.usePointStyle=true;
 const reduce=window.matchMedia('(prefers-reduced-motion: reduce)').matches;
 const base={responsive:true,maintainAspectRatio:false,animation:reduce?false:{duration:500},plugins:{legend:{display:false},tooltip:{backgroundColor:'#344c30',padding:12,cornerRadius:7,displayColors:false}},scales:{x:{grid:{display:false},border:{display:false},ticks:{font:{size:9}}},y:{grid:{color:'#eff3e9'},border:{display:false},beginAtZero:true,ticks:{font:{size:9},maxTicksLimit:5,callback:v=>v>=1000000?(v/1000000).toFixed(1)+'m':v>=1000?(v/1000)+'k':v}}}};
 new Chart(document.querySelector('#pipeline-chart'),{type:'bar',data:{labels:data.pipeline.Labels,datasets:[{data:data.pipeline.Values,backgroundColor:colors,borderRadius:5,maxBarThickness:37}]},options:base});
 new Chart(document.querySelector('#lead-chart'),{type:'doughnut',data:{labels:data.leads.Labels,datasets:[{data:data.leads.Values,backgroundColor:colors,borderColor:'#fff',borderWidth:4,hoverOffset:5}]},options:{responsive:true,maintainAspectRatio:false,animation:reduce?false:{duration:500},cutout:'76%',plugins:{legend:{position:'right',labels:{boxWidth:7,boxHeight:7,padding:15,font:{size:9}}},tooltip:{backgroundColor:'#344c30',padding:10}}}});
 const salesCanvas=document.querySelector('#sales-chart');const gradient=salesCanvas.getContext('2d').createLinearGradient(0,0,0,240);gradient.addColorStop(0,'rgba(164,187,122,.3)');gradient.addColorStop(1,'rgba(164,187,122,0)');
 new Chart(salesCanvas,{type:'line',data:{labels:data.sales.Labels,datasets:[{data:data.sales.Values,borderColor:'#99b079',borderWidth:2,pointRadius:3,pointBackgroundColor:'#fff',pointBorderWidth:2,fill:true,backgroundColor:gradient,tension:.38}]},options:base});
}
if(window.jQuery){window.jQuery(initializeCrm);}else{document.addEventListener('DOMContentLoaded',initializeCrm);}

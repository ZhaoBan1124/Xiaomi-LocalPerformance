'use strict';
const $=id=>document.getElementById(id);let current=null,group='',currentPage='performance';
function text(el,value){value=String(value??'');if(el.textContent!==value)el.textContent=value;}
function post(action,value=0){window.chrome.webview.postMessage({type:'action',action,value});}
function setPage(page){currentPage=page==='fan'?'fan':'performance';$('performance').hidden=currentPage!=='performance';$('fan').hidden=currentPage!=='fan';}
function update(s){
 current=s;$('insert-hotkey').disabled=!s.shortcuts;if(s.shortcuts){$('insert-hotkey').checked=!!s.shortcuts.insertEnabled;text($('shortcut-status'),s.shortcuts.fnKError||s.shortcuts.error||(s.shortcuts.fnKReady?'Fn+K 已就绪':'正在连接 Fn+K')+(s.shortcuts.insertRegistered?' · Insert 已启用':''));}const resolved=s.effectiveTheme==='dark'?'dark':'light';if(document.documentElement.dataset.theme!==resolved)document.documentElement.dataset.theme=resolved;for(const button of document.querySelectorAll('[data-action=theme]'))button.setAttribute('aria-pressed',String(Number(button.dataset.value)===(s.theme==='dark'?1:s.theme==='system'?2:0)));const allowed=Array.isArray(s.allowedModes)?s.allowedModes:[],key=allowed.join(',');
 if(group!==key){group=key;$('modes').replaceChildren(...allowed.map(id=>{const m=MODE_DATA[id],b=document.createElement('button');b.className='mode';b.dataset.action='mode';b.dataset.value=id;b.innerHTML='<span class="out-border"></span><svg viewBox="0 0 26 26" aria-hidden="true"><path fill-rule="evenodd" d="'+m.path+'"></path></svg><span></span>';b.lastChild.textContent=m.name;b.style.setProperty('--mode-color',m.color);return b;}));}
 const selected=MODE_DATA[s.mode]||{color:'var(--secondary)'};document.documentElement.style.setProperty('--mode-color',s.batteryColor||selected.color);document.documentElement.style.setProperty('--trail-color',(s.batteryColor||selected.color)+'66');
 for(const b of $('modes').children){b.classList.toggle('active',Number(b.dataset.value)===s.mode);b.disabled=!s.connected||s.busy;}
 text($('startup-hint'),s.isolatedData?'隔离测试不会更改 Windows 开机启动设置。':'登录 Windows 后在后台运行，可从系统托盘打开窗口。');
 const system=!s.nativeActive&&s.systemBattery&&s.systemBattery.source==='Windows'?s.systemBattery:null;
 const percentage=system?system.percent:s.batteryPercent;
 text($('battery-title'),system?system.title:s.batteryTitle);text($('battery-detail'),system?system.detail:s.batteryDetail);text($('mode-description'),s.modeDescription);
 const valid=Number.isInteger(percentage)&&percentage>=0&&percentage<=100&&(system!==null||s.ac!=null);
 $('battery-fill').style.width=valid?percentage+'%':'0%';
 $('battery-fill').parentElement.classList.toggle('system-reading',!!system&&valid);
 $('battery-fill').parentElement.classList.toggle('unknown',!valid);
 $('modes').parentElement.classList.toggle('unavailable',!s.nativeActive);
 const labels=['极佳','良好','正常','一般'];text($('health'),system&&system.capacityRatio?'Windows '+system.capacityRatio+' · 等级待确认':(labels[s.batteryHealthStatus]||'待确认')+(s.healthRatio?' · '+s.healthRatio:''));$('health').style.color=!labels[s.batteryHealthStatus]?'var(--secondary)':s.batteryHealthStatus===3?'#FA311B':'#36D167';text($('battery-original-status'),s.batteryOriginalInfo===1?'非原厂电池':'');
 const choice=$('local-components');choice.checked=!!s.useLocalComponents;choice.disabled=!!s.connecting||!!s.busy;
 text($('local-description'),s.connecting?'正在核验机型、版本、签名与服务…':s.localVerified?'已连接本机小米组件。关闭将重新启动本应用。':s.useLocalComponents?'连接异常。关闭后可重新选择。':'可选。连接已安装的小米电脑管家，核验通过后使用性能档位和 AI。');
 for(const [id,field] of [['turbo','aiScheduling'],['brightness','aiBrightness'],['startup','startup']]){const el=$(id);el.checked=field==='startup'?!!s[field]:s[field]===1;el.disabled=id==='startup'?!!s.isolatedData:(!s.connected||s.busy||![0,1].includes(s[field]));el.indeterminate=id!=='startup'&&![0,1].includes(s[field]);}
 $('turbo-card').hidden=!s.nativeActive||s.aiSchedulingSupport===0;
 $('brightness-card').hidden=!s.nativeActive||s.aiBrightnessSupport===0;
 if(s.aiSchedulingText&&s.nativeActive){text($('turbo-title'),s.aiSchedulingText[0]);text($('turbo-description'),s.aiSchedulingText[1]);}
 for(const el of document.querySelectorAll('.connection'))text(el,s.busy||s.connecting?'正在核对设备状态…':s.connected?'本机原厂组件 · '+s.releaseVersion:s.nativeActive?'原厂状态待确认 · '+(s.error||'正在连接本机服务'):'Windows 模式 · '+s.releaseVersion);
 for(const el of document.querySelectorAll('.feedback')){text(el,s.feedback||'');el.classList.toggle('error',!!s.feedbackError);}
 updatePrompt(s.nativePrompt);
}
document.addEventListener('change',e=>{if(e.target.matches('input[data-action]'))post(e.target.dataset.action,e.target.checked?1:0);});
document.addEventListener('click',e=>{const b=e.target.closest('button[data-action]');if(b&&!b.disabled)post(b.dataset.action,Number(b.dataset.value||0));});

let activePrompt='',promptTimer=null;
function updatePrompt(prompt){
 const dialog=$('native-prompt');if(!prompt){if(dialog.open)dialog.close();activePrompt='';if(promptTimer){clearInterval(promptTimer);promptTimer=null;}return;}
 const key=prompt.kind+':'+prompt.message;if(key===activePrompt)return;activePrompt=key;if(promptTimer){clearInterval(promptTimer);promptTimer=null;}
 const titles={powersave:'开启省电模式',power:'连接额定功率电源后开启',risk:'风险提示',battery20:'电池电量提醒',battery70:'电池电量提醒'};
 text($('prompt-title'),titles[prompt.kind]||'');text($('prompt-message'),prompt.message);$('prompt-cancel').hidden=prompt.kind==='power';$('prompt-insist').hidden=!(prompt.kind==='battery20'||prompt.kind==='battery70');
 text($('prompt-cancel'),'取消');text($('prompt-primary'),prompt.kind==='powersave'?'仍要开启':prompt.kind.startsWith('battery')?'开启极速模式':'确定');$('prompt-primary').dataset.value=prompt.kind.startsWith('battery')?'2':String(prompt.mode);$('prompt-insist').dataset.value='3';
 if(!dialog.open)dialog.showModal();
 if(prompt.kind==='powersave'){let remaining=10;text($('prompt-cancel'),'取消('+remaining+'s)');promptTimer=setInterval(()=>{remaining--;if(remaining<=0){clearInterval(promptTimer);promptTimer=null;post('cancel-native-prompt');}else text($('prompt-cancel'),'取消('+remaining+'s)');},1000);}
}
$('native-prompt').addEventListener('cancel',e=>{e.preventDefault();post('cancel-native-prompt');});

window.chrome.webview.addEventListener('message',e=>{if(e.data.type==='state')update(e.data.state);else if(e.data.type==='page')setPage(e.data.page);});
window.localDiagnostics=()=>{const el=$('settings-scroll'),style=getComputedStyle(el);return {engine:'WebView2 native scrolling',theme:document.documentElement.dataset.theme,themeSetting:current&&current.theme,bodyBackground:getComputedStyle(document.body).backgroundColor,cardBackground:getComputedStyle(document.querySelector('.card')).backgroundColor,textColor:getComputedStyle(document.body).color,appearanceOptionCount:document.querySelectorAll('[data-action=theme]').length,userAgent:navigator.userAgent,page:currentPage,palette:Object.entries(MODE_DATA).map(([id,m])=>({id:Number(id),name:m.name,color:m.color,trailColor:m.trailColor})),outerOverflow:getComputedStyle($('performance')).overflowY,overflowY:style.overflowY,scrollBehavior:style.scrollBehavior,wheelHandler:false,timerDrivenScrolling:false,clientHeight:el.clientHeight,scrollHeight:el.scrollHeight,scrollTop:el.scrollTop,modes:[...$('modes').children].map(b=>({id:Number(b.dataset.value),sourceColor:MODE_DATA[b.dataset.value].color,background:getComputedStyle(b).backgroundColor,selected:b.classList.contains('active')})),nativeDetection:current&&current.nativeDetection,brightnessSupport:current&&current.aiBrightnessSupport,brightnessSwitch:current&&current.aiBrightness,brightnessEffectiveState:current&&current.aiBrightnessEffective,deviceMode:current&&current.mode,connected:current&&current.connected,systemSource:current&&current.systemBattery&&current.systemBattery.source,batteryDetail:$('battery-detail').textContent,batteryTitle:$('battery-title').textContent,batteryTitleColor:getComputedStyle($('battery-title')).color,batteryBackground:getComputedStyle($('battery-fill').parentElement).backgroundColor,fill:$('battery-fill').style.width,health:$('health').textContent,reason:$('mode-description').textContent,startupDisabled:$('startup').disabled,releaseText:document.querySelector('.connection').textContent,localSelected:$('local-components').checked,localAvailable:!$('local-components').disabled,disabledHardware:['turbo','brightness'].every(id=>$(id).disabled),horizontalOverflow:document.body.scrollWidth>innerWidth};};
window.chrome.webview.postMessage({type:'ready'});

window.themeSurfaceDiagnostics=()=>{const colors=id=>{const e=document.getElementById(id),s=getComputedStyle(e);return {background:s.backgroundColor,color:s.color,border:s.borderTopColor};};return {theme:document.documentElement.dataset.theme,componentSwitch:colors('local-components'),dialog:colors('native-prompt'),dialogCancel:colors('prompt-cancel'),dialogPrimary:colors('prompt-primary'),appearance:[...document.querySelectorAll('.appearance-options button')].map(e=>({label:e.textContent,selected:e.getAttribute('aria-pressed')==='true',background:getComputedStyle(e).backgroundColor,color:getComputedStyle(e).color})),horizontalOverflow:document.body.scrollWidth>innerWidth};};

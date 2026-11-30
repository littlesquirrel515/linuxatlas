import {api,esc} from '/shared.js';
import {locale,localizedText} from '/i18n.js';

const en=locale==='en',storageKey='atlas.toolbox.v1';
const routes={app:'/',news:'/news/',guide:'/guides/',distro:'/distros/',desktop:'/desktops/'};
const kindLabels=en?{app:'Software',news:'News',guide:'Guide',distro:'Distribution',desktop:'Desktop environment'}:{app:'软件',news:'资讯',guide:'教程',distro:'发行版',desktop:'桌面环境'};
const valid=item=>item && Object.hasOwn(routes,item.kind) && typeof item.slug==='string' && /^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(item.slug) && item.slug.length<=100;
const key=item=>item.kind+':'+item.slug;
function read(){try{const data=JSON.parse(localStorage.getItem(storageKey)||'[]');return Array.isArray(data)?data.filter(valid).slice(0,100):[]}catch{return []}}
function write(items){localStorage.setItem(storageKey,JSON.stringify(items.slice(0,100)))}
export function itemUrl(item){return item.kind==='app'?`/?app=${encodeURIComponent(item.slug)}&lang=${locale}`:`${routes[item.kind]}${encodeURIComponent(item.slug)}?lang=${locale}`}
export async function share(title,url,result){
 try{if(navigator.share){await navigator.share({title,url});result.textContent=en?'Shared':'已分享'}else{await navigator.clipboard.writeText(url);result.textContent=en?'Link copied':'链接已复制'}}
 catch(error){if(error.name!=='AbortError'){result.replaceChildren();const input=document.createElement('input');input.value=url;input.readOnly=true;input.setAttribute('aria-label',en?'Copy this link':'请复制此链接');result.append(input);input.select()}}
}
export function attachActions(scope,item){
 if(!valid(item))return;
 const target=scope.querySelector('.hero,.article-shell');if(!target)return;
 const actions=document.createElement('div');actions.className='engagement-actions row';
 actions.innerHTML=`<button type="button" class="secondary save-item"></button><button type="button" class="secondary share-item">${en?'Share':'分享'}</button><a href="/community?lang=${locale}">${en?'Discuss with the community':'与社区交流'} →</a><span class="action-result" role="status"></span>`;
 const save=actions.querySelector('.save-item'),result=actions.querySelector('.action-result');
 const refresh=()=>{const active=read().some(x=>key(x)===key(item));save.setAttribute('aria-pressed',String(active));save.textContent=active?(en?'Saved ✓':'已收藏 ✓'):(en?'Save to toolbox':'收藏到工具箱')};
 save.onclick=()=>{try{const items=read(),active=items.some(x=>key(x)===key(item));if(!active && items.length>=100){result.textContent=en?'Your toolbox is full (100 items).':'工具箱已满（100 项），请先整理。';return}write(active?items.filter(x=>key(x)!==key(item)):[{kind:item.kind,slug:item.slug,title:String(item.title||item.slug).slice(0,200)},...items]);refresh();result.textContent=en?'Stored in this browser only.':'收藏保存在当前浏览器，可在“我的工具箱”查看。'}catch{result.textContent=en?'Browser storage is unavailable.':'浏览器存储不可用，未能保存收藏。'}};
 actions.querySelector('.share-item').onclick=()=>share(item.title,new URL(itemUrl(item),location.origin).href,result);
 refresh();target.append(actions);
}
async function resolve(item){const data=await api(item.kind==='app'?'/api/v1/applications/'+encodeURIComponent(item.slug):`/api/v1/content/${item.kind}/${encodeURIComponent(item.slug)}`);return {...item,title:localizedText(data.name||data.title,item.slug),summary:localizedText(data.summary,'An English summary is not available yet.')}}

export async function renderToolbox(root){
 const raw=new URLSearchParams(location.search).get('items');
 const shared=raw!==null;
 const entries=shared?raw.split(',').slice(0,30).map(s=>{const[kind,slug]=s.split(':');return{kind,slug}}).filter(valid):read();
 const items=[...new Map(entries.map(x=>[key(x),x])).values()];
 root.innerHTML=`<section class="hero"><div class="eyebrow">LINUX TOOLBOX</div><h1>${shared?(en?'Shared Linux toolbox':'分享的 Linux 工具箱'):(en?'My Linux toolbox':'我的 Linux 工具箱')}</h1><p>${en?'Keep software, guides and desktop ideas for your next Linux setup. Saved items stay in this browser; clearing browser data removes them.':'把软件、发行版、桌面与教程留给下一次配置 Linux 的自己。收藏保存在当前浏览器，清除浏览器数据会移除它们。'}</p><div class="row"><button id="toolbox-share" ${!items.length?'disabled':''}>${en?'Share this list':'分享这份清单'}</button>${shared?`<button id="toolbox-import" class="secondary">${en?'Save this list':'收藏这份清单'}</button>`:''}<a href="/community?lang=${locale}">${en?'Share your setup experience':'分享你的使用经验'} →</a></div><p id="toolbox-result" role="status"></p></section><section class="grid" id="saved-items"><p>${en?'Loading your list…':'正在核对清单…'}</p></section>`;
 const resolved=await Promise.all(items.map(async item=>{try{return{...await resolve(item),available:true}}catch{return{...item,title:localizedText(item.title,item.slug),available:false}}}));
 const grid=root.querySelector('#saved-items'),result=root.querySelector('#toolbox-result');
 grid.innerHTML=resolved.map(item=>`<article class="panel"><span class="tag">${esc(kindLabels[item.kind])}</span><h2>${esc(item.title)}</h2><p>${esc(item.available?item.summary:(en?'Currently unavailable; it may have been unpublished.':'当前无法获取资料，可能已下架或暂时不可用。'))}</p>${item.available?`<a href="${esc(itemUrl(item))}">${en?'View details':'查看详情'} →</a>`:''}${!shared?`<button class="secondary remove-saved" data-key="${esc(key(item))}">${en?'Remove':'移除'}</button>`:''}</article>`).join('')||`<div class="empty"><h2>${en?'Build your first toolbox':'建立你的第一份工具箱'}</h2><p>${en?'Open a software or guide page and select Save to toolbox.':'打开软件或图鉴详情，点击“收藏到工具箱”。'}</p><a class="button" href="/?lang=${locale}">${en?'Browse software':'去选软件'}</a></div>`;
 grid.querySelectorAll('.remove-saved').forEach(button=>button.onclick=()=>{try{write(read().filter(x=>key(x)!==button.dataset.key));renderToolbox(root)}catch{result.textContent=en?'Unable to update browser storage.':'无法更新浏览器存储。'}});
 root.querySelector('#toolbox-share').onclick=()=>{const url=new URL('/saved',location.origin);url.searchParams.set('lang',locale);url.searchParams.set('items',items.slice(0,30).map(key).join(','));share(en?'My Linux Atlas toolbox':'我的 Linux Atlas 工具箱',url.href,result);if(items.length>30)result.textContent=en?'Sharing the first 30 items.':'本次分享前 30 项。'};
 const importButton=root.querySelector('#toolbox-import');if(importButton)importButton.onclick=()=>{try{const combined=[...new Map([...resolved.filter(x=>x.available).map(({kind,slug,title})=>({kind,slug,title})),...read()].map(x=>[key(x),x])).values()];if(combined.length>100){result.textContent=en?'The combined list exceeds 100 items. Remove some saved items first.':'合并后超过 100 项，请先整理已有收藏。';return}write(combined);result.textContent=en?'Available items saved to this browser.':'已将可用条目收藏到当前浏览器。'}catch{result.textContent=en?'Unable to save in this browser.':'无法在此浏览器保存。'}};
}

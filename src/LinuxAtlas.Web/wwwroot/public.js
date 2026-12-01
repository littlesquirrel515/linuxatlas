import{api,esc,icon,safeUrl}from'/shared.js';
import{locale,t,localizedText,containsHan}from'/i18n.js';
import{markdown}from'/markdown.js';
import '/navigation.js';
import{renderEditorial,enrichCatalog,enrichApplication}from'/editorial.js?v=media-1';
import{renderUpdateCenter}from'/updates.js';
import {attachActions,renderToolbox} from '/engagement.js';
import {renderCommunity} from '/community.js?v=media-1';
const root=document.querySelector('#app');
const en=locale==='en';
if(en){
    document.title='Linux Atlas · Discover Linux software';
    document.querySelector('meta[name="description"]').content='Browse Linux software, find apps by category, and check official installation sources.';
}
root.querySelector('p').textContent=en?'Loading Linux Atlas…':'正在加载软件目录…';
const englishLicenses={
    '专有服务':'Proprietary service','专有服务 / 开源组件':'Proprietary service / open-source components',
    '专有许可':'Proprietary','专有许可（详见官网）':'Proprietary (see official website)',
    '多种许可':'Multiple licenses','多许可证（详见来源）':'Multiple licenses (see source)',
    'GPL-3.0 / 服务条款':'GPL-3.0 / terms of service'
};
const licenseName=value=>en?(englishLicenses[value]||localizedText(value,'See official source')):value;
const appName=app=>localizedText(app.name,app.slug);
const appSummary=app=>localizedText(app.summary,'An English summary is not available yet.');
function packageType(channel){
    return en&&channel.packageType==='官方指南'?'Documentation':localizedText(channel.packageType,'Installation information');
}
function channelName(channel){
    if(!en||!containsHan(channel.name))return channel.name;
    if(channel.name.startsWith('Flathub'))return channel.name.includes('未验证')?'Flathub (unverified)':'Flathub';
    if(channel.name.includes('GitHub Releases'))return 'GitHub Releases';
    if(packageType(channel)==='Documentation')return 'Project website and documentation';
    if(channel.name.includes('发行版'))return 'Distribution packages';
    return channel.name.includes('官方')?'Official download or documentation':packageType(channel);
}

const categoryGroups=locale==='en'?
 [{name:'Work & create',slugs:['office','productivity','graphics','multimedia']},{name:'Develop & manage',slugs:['development','ai','system','utilities','network','security']},{name:'Play & connect',slugs:['games','communication','web']},{name:'Learn & explore',slugs:['education','science']}]:
 [{name:'工作与创作',slugs:['office','productivity','graphics','multimedia']},{name:'开发与系统',slugs:['development','ai','system','utilities','network','security']},{name:'娱乐与交流',slugs:['games','communication','web']},{name:'学习与专业',slugs:['education','science']}];
const categoryIcons={office:'▤',productivity:'✓',graphics:'◇',multimedia:'▶',development:'</>',ai:'✦',system:'⚙',utilities:'⌁',network:'⇄',security:'◈',games:'◆',communication:'✉',web:'◎',education:'▣',science:'△'};
function categoryHref(slug){const p=new URLSearchParams();if(slug)p.set('category',slug);p.set('lang',locale);return '/?'+p}
function categoryLinks(cats,active,total){const bySlug=new Map(cats.map(c=>[c.slug,c]));return `<a class="category-link ${!active?'active':''}" href="${categoryHref('')}" ${!active?'aria-current="page"':''}><span class="category-icon">⌂</span><span>${t('allCategories')}</span><strong>${total}</strong></a>`+categoryGroups.map(g=>`<section class="category-group"><h3>${g.name}</h3>${g.slugs.map(slug=>bySlug.get(slug)).filter(Boolean).map(c=>`<a class="category-link ${active===c.slug?'active':''}" href="${categoryHref(c.slug)}" ${active===c.slug?'aria-current="page"':''}><span class="category-icon">${categoryIcons[c.slug]||'·'}</span><span>${esc(c.name)}</span><strong>${c.applicationCount||0}</strong></a>`).join('')}</section>`).join('')}
function catalogNavigation(cats,active,total){if(active)total=cats.reduce((sum,c)=>sum+(c.applicationCount||0),0);const links=categoryLinks(cats,active,total),popular=['development','games','office','utilities','productivity'].map(x=>cats.find(c=>c.slug===x)).filter(Boolean);return `<aside class="category-directory" aria-label="${t('browseCategories')}"><div class="category-directory-head"><span>${t('browseCategories')}</span><small>${cats.length}</small></div>${links}</aside><div class="mobile-categories"><div class="category-chips"><a class="tag ${!active?'active':''}" href="${categoryHref('')}">${t('allCategories')}</a>${popular.map(c=>`<a class="tag ${active===c.slug?'active':''}" href="${categoryHref(c.slug)}">${esc(c.name)} <small>${c.applicationCount||0}</small></a>`).join('')}</div><button id="open-categories" class="secondary">${t('categoryMenu')} · ${cats.length}</button><dialog id="category-dialog"><div class="dialog-head"><h2>${t('browseCategories')}</h2><button id="close-categories" class="secondary" aria-label="${locale==='en'?'Close':'关闭'}">×</button></div><div class="dialog-scroll">${links}</div></dialog></div>`}
async function render(){try{
if(location.pathname==='/saved')return await renderToolbox(root);
if(location.pathname==='/community'||location.pathname.startsWith('/community/'))return await renderCommunity(root);
if(location.pathname!=='/')return location.pathname==='/updates'?await renderUpdateCenter(root):await renderEditorial(root);
const params=new URLSearchParams(location.search),slug=params.get('app');
if(slug){const a=await api('/api/v1/applications/'+encodeURIComponent(slug));a.name=appName(a);document.title=a.name+' · Linux Atlas';root.innerHTML=`<a href="/">${t('back')}</a><section class="hero"><div class="row">${icon(a)}<div><div class="eyebrow">LINUX APPLICATION</div><h1>${esc(a.name)}</h1></div></div><p class="muted">${esc(appSummary(a))}</p><div class="tags">${a.categories.map(c=>`<a class="tag" href="/?category=${encodeURIComponent(c.slug)}&lang=${locale}">${esc(c.name)}</a>`).join('')}</div></section><div class="detail"><article><h2>${t('intro')}</h2><div class="prose">${markdown(localizedText(a.description,appSummary(a)))}</div><h2>${t('sources')}</h2><p class="muted">${t('sourceTip')}</p>${a.channels.length?a.channels.map((c,i)=>`<section class="panel channel"><h3>${esc(channelName(c))}</h3><div class="tags"><span class="tag package-format">${esc(packageType(c))}</span>${c.version?`<span class="tag">${esc(c.version)}</span>`:''}</div>${c.installCommand?`<code>${esc(c.installCommand)}</code><button class="secondary copy" data-i="${i}">${locale==='en'?'Copy':'复制命令'}</button> `:''}<a class="button" href="${esc(safeUrl(c.sourceUrl))}" target="_blank" rel="noopener noreferrer">${t('openSource')}</a></section>`).join(''):`<div class="empty">${t('noSources')}</div>`}</article><aside><div class="panel"><h2>${t('profile')}</h2><p>${t('license')}：${esc(a.license?licenseName(a.license):(en?'Not listed':'未填写'))}</p><p class="muted">${t('updated')}：${new Date(a.updatedAt).toLocaleDateString(locale)}</p>${safeUrl(a.websiteUrl)?`<a href="${esc(safeUrl(a.websiteUrl))}" target="_blank" rel="noopener noreferrer">${t('website')}</a>`:''}</div></aside></div><section id="related"></section>`;root.querySelectorAll('.copy').forEach(b=>b.onclick=async()=>{try{await navigator.clipboard.writeText(a.channels[+b.dataset.i].installCommand);b.textContent=locale==='en'?'Copied':'已复制'}catch{b.textContent=locale==='en'?'Select and copy manually':'请手动选中命令复制'}});await enrichApplication(root,a);const related=await api('/api/v1/applications/'+encodeURIComponent(slug)+'/related');if(related.length)document.querySelector('#related').innerHTML=`<h2>${t('related')}</h2><div class="grid">${related.map(x=>`<a class="card" href="/?app=${encodeURIComponent(x.slug)}&lang=${locale}">${icon(x)}<h3>${esc(appName(x))}</h3><p>${esc(appSummary(x))}</p></a>`).join('')}</div>`;return;}
const cats=await api('/api/v1/categories?lang='+locale),data=await api('/api/v1/applications?'+params),active=params.get('category')||'';root.innerHTML=`<section class="hero"><div class="eyebrow">YOUR LINUX SOFTWARE DIRECTORY</div><h1>${t('homeTitle')}</h1><p class="muted">${t('homeLead')}</p><form class="searchbar"><input name="q" aria-label="${t('search')}" placeholder="${t('searchPlaceholder')}" value="${esc(params.get('q'))}"><input type="hidden" name="lang" value="${locale}"><select name="category"><option value="">${t('allCategories')}</option>${cats.map(c=>`<option value="${esc(c.slug)}" ${active===c.slug?'selected':''}>${esc(c.name)}</option>`).join('')}</select><button>${t('search')}</button></form></section><div class="catalog-layout">${catalogNavigation(cats,active,active?cats.find(c=>c.slug===active)?.applicationCount||data.total:data.total)}<section class="catalog-results"><div class="row spread catalog-heading"><div><div class="eyebrow">${active?esc(cats.find(c=>c.slug===active)?.name||t('directory')):'LINUX APPS'}</div><h2>${params.get('q')?t('results'):t('directory')}</h2></div><span class="muted">${data.total} ${t('published')}</span></div>${data.items.length?`<div class="grid">${data.items.map(a=>`<a class="card" href="/?app=${encodeURIComponent(a.slug)}&lang=${locale}">${icon(a)}<h2>${esc(appName(a))}</h2><p>${esc(appSummary(a))}</p><div class="tags">${a.categories.map(c=>`<span class="tag">${esc(c.name)}</span>`).join('')}${a.license?`<span class="tag">${esc(licenseName(a.license))}</span>`:''}</div></a>`).join('')}</div>`:`<div class="empty">${t('empty')}</div>`}<div class="pager"><button id="prev" class="secondary" ${data.page<=1?'disabled':''}>${t('previous')}</button><span>${data.page} / ${Math.max(1,Math.ceil(data.total/24))}</span><button id="next" class="secondary" ${data.page*24>=data.total?'disabled':''}>${t('next')}</button></div></section></div>`;for(const [id,delta]of[['prev',-1],['next',1]])document.getElementById(id).onclick=()=>{params.set('page',data.page+delta);params.set('lang',locale);location.search=params.toString()};const dialog=document.querySelector('#category-dialog');document.querySelector('#open-categories').onclick=()=>dialog.showModal();document.querySelector('#close-categories').onclick=()=>dialog.close();dialog.onclick=e=>{if(e.target===dialog)dialog.close()};
await enrichCatalog(root,cats);
}catch(e){root.innerHTML=`<div class="error">${e.status===404?(en?'This page or software profile could not be found.':'该页面或软件资料不存在。'):esc(e.message)}</div><a href="/?lang=${locale}">${t('back')}</a>`}}
render();

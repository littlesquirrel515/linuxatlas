import{api,esc,safeUrl}from'/shared.js';
import{locale,t,localizedText}from'/i18n.js';
import{markdown}from'/markdown.js';
import{attachUpdateReport}from'/updates.js';
import {attachActions} from '/engagement.js';
import {editorialImage,mediaImage,mediaFigure,siteImages} from '/editorial-media.js?v=media-2';
const en=locale==='en';
const sourceNames={'KDE 官方公告':'KDE Announcements','GIMP 官方新闻':'GIMP News','Linux Mint 官方博客':'Linux Mint Blog','Paint.NET 官方论坛 / 作者 Rick Brewster':'Paint.NET forum / Rick Brewster'};
const sourceName=name=>en?(sourceNames[name]||localizedText(name,'Original publisher')):name;
const contentTitle=content=>localizedText(content.title,content.slug);
const translationPending='An English translation is not available yet.';
const route={news:'news',guide:'guides',distro:'distros',desktop:'desktops',page:'pages'};
const label=locale==='en'?{news:'Linux Daily',guide:'Getting started',distro:'Distributions',desktop:'Desktop environments',page:'Site information'}:{news:'Linux 日报',guide:'新手起步',distro:'发行版导航',desktop:'桌面环境图鉴',page:'站点信息'};
const date=v=>v?new Date(v).toLocaleDateString(locale,{timeZone:'Asia/Shanghai'}):'';
function gallery(urls,title){const slides=(urls||[]).map(safeUrl).filter(Boolean);if(!slides.length)return'';return `<section class="media-gallery" tabindex="0" aria-label="${esc(title)}"><div class="gallery-stage"><button type="button" class="gallery-arrow gallery-prev" aria-label="${locale==='en'?'Previous image':'上一张'}">‹</button><a class="gallery-open" href="${esc(slides[0])}" target="_blank" rel="noopener noreferrer"><img class="gallery-main" src="${esc(slides[0])}" alt="${esc(title)} 1" referrerpolicy="no-referrer"></a><button type="button" class="gallery-arrow gallery-next" aria-label="${locale==='en'?'Next image':'下一张'}">›</button><span class="gallery-counter">1 / ${slides.length}</span></div><div class="gallery-thumbs">${slides.map((url,i)=>`<button type="button" data-index="${i}" aria-label="${locale==='en'?'Show image':'查看图片'} ${i+1}"><img src="${esc(url)}" alt="" loading="lazy" referrerpolicy="no-referrer"></button>`).join('')}</div></section>`}
function bindGalleries(scope){scope.querySelectorAll('.media-gallery').forEach(g=>{const thumbs=[...g.querySelectorAll('.gallery-thumbs button')],main=g.querySelector('.gallery-main'),open=g.querySelector('.gallery-open'),counter=g.querySelector('.gallery-counter');let index=0;const show=i=>{index=(i+thumbs.length)%thumbs.length;const image=thumbs[index].querySelector('img');main.src=image.src;main.alt=`${g.getAttribute('aria-label')} ${index+1}`;open.href=image.src;counter.textContent=`${index+1} / ${thumbs.length}`;thumbs.forEach((x,n)=>x.classList.toggle('active',n===index))};thumbs.forEach((x,i)=>x.onclick=()=>show(i));g.querySelector('.gallery-prev').onclick=()=>show(index-1);g.querySelector('.gallery-next').onclick=()=>show(index+1);g.onkeydown=e=>{if(e.key==='ArrowLeft'){e.preventDefault();show(index-1)}if(e.key==='ArrowRight'){e.preventDefault();show(index+1)}};show(0)})}
const link=l=>`<a class="resource-link" href="${esc(safeUrl(l.url))}" target="_blank" rel="noopener noreferrer"><span>${esc(localizedText(l.label,'Open resource'))}</span><span>↗</span></a>`;
function card(c){
 const image=editorialImage(c)||(c.screenshots?.length?{url:c.screenshots[0],alt:contentTitle(c)}:undefined);
 const count=c.screenshots?.length;
 const cover=image?`<div class="content-cover">${mediaImage(image,true)}${count>1?`<span>${count} ${en?'visuals':'张图片'}</span>`:''}</div>`:'';
 return `<a class="card content-card" href="/${route[c.kind]}/${encodeURIComponent(c.slug)}?lang=${locale}">${cover}<div class="eyebrow">${esc(localizedText(c.topic,label[c.kind]))}</div><h2>${esc(contentTitle(c))}</h2><p>${esc(localizedText(c.summary,translationPending))}</p><span class="link-label">${c.kind==='distro'?t('docs'):t('read')} →</span></a>`;
}
const newsDayFormat=new Intl.DateTimeFormat(locale,{
 timeZone:'Asia/Shanghai',year:'numeric',month:'long',day:'numeric',weekday:'short'
});
const newsTimeFormat=new Intl.DateTimeFormat(locale,{
 timeZone:'Asia/Shanghai',hour:'2-digit',minute:'2-digit',hourCycle:'h23'
});
function newsRow(c){
 const href=`/news/${encodeURIComponent(c.slug)}?lang=${locale}`;
 const published=new Date(c.sourcePublishedAt||c.publishedAt);
 // Curated date-only sources use midnight UTC. Show their day without implying an exact time.
 const hasTime=!c.sourcePublishedAt||published.toISOString().slice(11,19)!=='00:00:00';
 const time=hasTime?`<time datetime="${published.toISOString()}" title="${en?'Beijing time (UTC+8)':'北京时间（UTC+8）'}">${newsTimeFormat.format(published)}</time>`:'';
 return `<li class="news-item"><a class="news-row" href="${href}"><span class="news-row-copy"><strong>${esc(contentTitle(c))}</strong><span class="news-row-source">${esc(sourceName(c.sourceName))}</span></span>${time}</a></li>`;
}
const newsViews=['list','articles'];
const newsPreference='atlas.news.view';
function getNewsView(params){
 const requested=params.get('view');
 try{
  if(newsViews.includes(requested)){
   localStorage.setItem(newsPreference,requested);
   return requested;
  }
  const saved=localStorage.getItem(newsPreference);
  return newsViews.includes(saved)?saved:'list';
 }catch{return newsViews.includes(requested)?requested:'list';}
}
function newsViewOptions(params,view){
 const labels=en?['List','Articles']:['列表','图文'];
 const options=newsViews.map((choice,index)=>{
  const query=new URLSearchParams(params);
  query.set('lang',locale);
  query.set('view',choice);
  return `<a href="/news?${esc(query)}"${choice===view?' aria-current="true"':''}>${labels[index]}</a>`;
 });
 return `<nav class="news-views" aria-label="${en?'News view':'日报视图'}">${options.join('')}</nav>`;
}
function timelineArticle(c){
 const href=`/news/${encodeURIComponent(c.slug)}?lang=${locale}`;
 const media=editorialImage(c);
 return `<article class="news-item news-article${media?' has-media':''}">${media?`<a class="news-thumb" href="${href}" aria-hidden="true" tabindex="-1">${mediaImage(media,true)}</a>`:''}<div class="news-article-copy"><span class="tag">${esc(localizedText(c.topic,label.news))}</span><h3><a href="${href}">${esc(contentTitle(c))}</a></h3><p>${esc(localizedText(c.summary,translationPending))}</p><span class="muted">${esc(sourceName(c.sourceName))} · ${en?'Catalogued':'本站收录'} ${date(c.publishedAt)}</span></div></article>`;
}
function newsIndex(items,params){
 const view=getNewsView(params);
 const days=new Map();
 for(const article of items){
  const day=newsDayFormat.format(new Date(article.sourcePublishedAt||article.publishedAt));
  if(!days.has(day))days.set(day,[]);
  days.get(day).push(article);
 }
 const sections=[...days].map(([day,rows])=>`<section class="news-day"><h2>${esc(day)}</h2>${view==='list'?`<ul class="news-headlines" role="list">${rows.map(newsRow).join('')}</ul>`:`<div class="news-articles">${rows.map(timelineArticle).join('')}</div>`}</section>`).join('');
 return `<section class="news-index"><div class="news-index-header"><div><h1>${label.news}</h1><p>${en?'Latest stories by original publication date':'按原文发布日期浏览'}</p></div><div class="row">${newsViewOptions(params,view)}<a class="button" href="/feed.xml?lang=${locale}">${t('rss')}</a><a href="/pages/editorial?lang=${locale}">${t('editorial')} →</a></div></div>${sections||`<div class="empty">${en?'No news has been published yet.':'本栏目暂时没有已发布资讯。'}</div>`}</section>`;
}
function communityContacts(site){
 const textCard=(name,value)=>value?`<div class="community-card"><span>${name}</span><strong>${esc(value)}</strong></div>`:'';
 const linkCard=(name,value,url)=>url?`<a class="community-card" href="${esc(url)}" target="_blank" rel="noopener noreferrer"><span>${name}</span><strong>${esc(value)} ↗</strong></a>`:'';
 const qr=(url,description)=>url?`<figure class="community-qr"><img src="${esc(url)}" alt="${description}" loading="lazy"><figcaption>${description}</figcaption></figure>`:'';
 const telegram=safeUrl(site.telegramUrl);
 const telegramUser=telegram?new URL(telegram):null;
 const handle=telegramUser?.hostname==='t.me'&&/^\/[a-z0-9_]+\/?$/i.test(telegramUser.pathname)
  ?'@'+telegramUser.pathname.split('/')[1]:'Open Telegram';
 const cards=en?linkCard('Telegram',handle,telegram):[
  textCard('微信号',site.wechatId),
  textCard('QQ 号',site.qqId),
  textCard('QQ 群',site.qqGroupId),
  linkCard('知识星球','查看社群',safeUrl(site.knowledgePlanetUrl))
 ].join('');
 const images=en?'':qr(safeUrl(site.wechatFriendQrUrl),'微信扫码加好友')+
  qr(safeUrl(site.knowledgePlanetQrUrl),'知识星球二维码');
 const summary=en?site.joinSummaryEn:site.joinSummaryZh;
 return `<section class="community-panel"><h2>${en?'Community contacts':'社区联系方式'}</h2>${summary?`<p>${esc(summary)}</p>`:''}${cards?`<div class="community-links">${cards}</div>`:''}${images}<div class="row"><a class="button" href="/contribute?lang=${locale}">${en?'Apply to contribute':'申请成为投稿者'}</a><a href="/updates?lang=${locale}">${en?'Report an update or correction':'提交更新与纠错'} →</a></div>${!cards&&!images?`<p class="muted">${en?'Community contacts are being prepared. Contribution and correction channels are available now.':'社群账号尚未配置；投稿申请与更新纠错入口已经可以使用。'}</p>`:''}</section>`;
}
function source(c){return c.sourceUrl?`<div class="source-box"><strong>${t('source')}：${esc(sourceName(c.sourceName))}</strong><p>${c.sourcePublishedAt?t('originalDate')+'：'+date(c.sourcePublishedAt)+' · ':''}${locale==='en'?'Catalogued':'本站收录'}：${date(c.publishedAt)}</p><a href="${esc(safeUrl(c.sourceUrl))}" target="_blank" rel="noopener noreferrer">${locale==='en'?'Read original source ↗':'阅读原始来源 ↗'}</a></div>`:''}
export async function renderEditorial(root){
 const parts=location.pathname.split('/').filter(Boolean),isContact=parts[0]==='contact',kind=isContact?'page':({news:'news',guides:'guide',distros:'distro',desktops:'desktop',pages:'page'}[parts[0]]),slug=isContact?'contact':parts[1];
 if(slug){const c=await api(`/api/v1/content/${kind}/${encodeURIComponent(slug)}`);document.title=contentTitle(c)+' · Linux Atlas';root.innerHTML=`<div class="article-shell"><a href="/${route[kind]}?lang=${locale}">${kind==='page'?(locale==='en'?'Home':'首页'):'← '+label[kind]}</a><div class="eyebrow article-kicker">${esc(localizedText(c.topic,label[kind]))}</div><h1>${esc(contentTitle(c))}</h1><p class="article-lead">${esc(localizedText(c.summary,translationPending))}</p>${kind==='news'?`<p class="muted">${t('originalDate')} ${date(c.sourcePublishedAt)} · ${locale==='en'?'Catalogued':'本站收录'} ${date(c.publishedAt)}</p>`:''}<div class="prose article-body">${markdown(localizedText(c.body,translationPending))}</div>${source(c)}${c.links.length?`<h2>${locale==='en'?'Official resources':'继续前往官方资料'}</h2><div class="resource-list">`+c.links.map(link).join('')+'</div>':''}${c.relatedApplicationSlug?`<a class="button" href="/?app=${encodeURIComponent(c.relatedApplicationSlug)}&lang=${locale}">${locale==='en'?'Related software profile':'查看相关软件资料'} →</a>`:''}<div id="page-extra"></div><p class="muted article-end">${t('updated')}：${date(c.updatedAt)} · <a href="/contact?lang=${locale}">${locale==='en'?'Report an issue':'反馈此页问题'}</a></p></div>`;
 const figures=(c.screenshots?.length?gallery(c.screenshots,contentTitle(c)):'')+mediaFigure(editorialImage(c));
 if(figures){root.querySelector('.article-lead').insertAdjacentHTML('afterend',figures);bindGalleries(root)}
 if(kind!=='page')attachActions(root,{kind,slug:c.slug,title:contentTitle(c)});
 if(kind==='page'){root.querySelector('.article-shell>a').href='/';const site=await api('/api/v1/site');const extra=document.querySelector('#page-extra');if(slug==='about')extra.innerHTML=`<div class="panel">${en?'Maintained by ':'项目维护：'}${esc(localizedText(site.operatorName,'Linux Atlas team'))} · <a href="/join?lang=${locale}">${locale==='en'?'Join us':'加入我们'} →</a></div>`;
 if(slug==='join')extra.innerHTML=communityContacts(site);
 if(slug==='contact'){const en=locale==='en';extra.innerHTML=`<div class="panel"><h2>${en?'Contact the project':'联系项目维护者'}</h2><p>${esc(localizedText(site.operatorName,'Linux Atlas team'))}</p>${site.contactEmail?`<p>${en?'Public email':'公开邮箱'}：<a href="mailto:${esc(site.contactEmail)}">${esc(site.contactEmail)}</a></p>`:''}${site.feedbackUrl?link({label:en?'Other feedback channel':'其他反馈入口',url:site.feedbackUrl}):''}<form id="feedback"><div class="form-grid"><label>${en?'Name':'称呼'} *<input name="name" required maxlength="100" autocomplete="name"></label><label>${en?'Email (optional, for replies)':'邮箱（选填，用于回复）'}<input name="email" type="email" maxlength="254" autocomplete="email"></label><label class="full">${en?'Subject':'主题'} *<input name="subject" required maxlength="200"></label><label class="full">${en?'Message':'反馈内容'} *<textarea name="message" required maxlength="5000" placeholder="${en?'Include the relevant software or page URL.':'请附相关软件或页面链接。'}"></textarea></label></div><label class="hidden" aria-hidden="true">Website<input name="website" tabindex="-1" autocomplete="off"></label><p class="muted">${en?'Submissions are visible only to administrators. Never include passwords or secrets.':'提交内容仅供后台处理，不公开。勿填写密码等敏感信息。'}</p><button>${en?'Send feedback':'提交反馈'}</button><div id="feedback-result" role="status" aria-live="polite"></div></form></div>`;document.querySelector('#feedback').onsubmit=async e=>{e.preventDefault();const button=e.target.querySelector('button'),result=document.querySelector('#feedback-result');button.disabled=true;try{const r=await api('/api/v1/feedback',{method:'POST',body:JSON.stringify(Object.fromEntries(new FormData(e.target)))});result.className='notice';result.textContent=en?'Feedback saved. Reference: '+r.id:'反馈已保存，编号：'+r.id+'。维护者可在后台查看。';e.target.reset()}catch(err){result.className='error';result.textContent=err.message}finally{button.disabled=false}};}}
 return;
 }
 const params=new URLSearchParams(location.search),p=Number(params.get('page')||1);const data=await api(`/api/v1/content?kind=${kind}&page=${p}&topic=${encodeURIComponent(params.get('topic')||'')}`);document.title=label[kind]+' · Linux Atlas';
 const intro=kind==='news'?'':en?(kind==='guide'?'Get a clear next step, then continue to official documentation.':kind==='desktop'?'Compare upstream desktop workflows, technology choices and official visuals before choosing a distribution edition.':'Identify your distribution and release, then use its official resources.'):(kind==='guide'?'先给你一个明确的下一步，再带你前往官方文档。':kind==='desktop'?'从工作流、技术栈、适用人群与官方截图理解桌面环境，再选择合适的发行版版本。':'确认发行版和版本，再查找适合自己系统的官方资料。');
 const index=kind==='news'?newsIndex(data.items,params):`<section class="hero"><div class="eyebrow">${kind==='guide'?'YOUR FIRST STEPS':kind==='desktop'?'DESKTOP ENVIRONMENT ATLAS':'DISTRO DOCUMENTATION'}</div><h1>${label[kind]}</h1><p class="article-lead">${intro}</p></section><div class="grid">${data.items.slice().sort((a,b)=>contentTitle(a).localeCompare(contentTitle(b),locale)).map(card).join('')}</div>`;
 root.innerHTML=index+`<div class="pager"><button id="prev" class="secondary" ${p<=1?'disabled':''}>${t('prev')}</button><span>${p} / ${Math.max(1,Math.ceil(data.total/data.pageSize))}</span><button id="next" class="secondary" ${p*data.pageSize>=data.total?'disabled':''}>${t('next')}</button></div>`;
 for(const[id,delta]of[['prev',-1],['next',1]])document.getElementById(id).onclick=()=>{params.set('page',p+delta);location.search=params};
}
export async function enrichCatalog(root,cats){
 root.insertAdjacentHTML('afterbegin',`<section class="panel engagement-banner"><div><strong>${locale==='en'?'Build your Linux toolbox':'找到好软件，留下自己的工具箱'}</strong><p class="muted">${locale==='en'?'Save useful profiles, share your list, and compare setups with other Linux users.':'收藏实用资料、分享软件清单，也把你的实测经验带给其他 Linux 用户。'}</p></div><div class="row"><a class="button" href="/saved?lang=${locale}">${locale==='en'?'My toolbox':'我的工具箱'}</a><a href="/community?lang=${locale}">${locale==='en'?'Community':'社区交流'} →</a></div></section>`);
 const hero=root.querySelector('.hero');hero.classList.add('editorial-hero');hero.insertAdjacentHTML('afterbegin',mediaFigure(siteImages.catalog,'editorial-hero-art'));
 hero.insertAdjacentHTML('beforeend',`<div class="home-paths"><a href="/news?lang=${locale}"><strong>${locale==='en'?'Linux Daily':'Linux 日报'} ↗</strong><span>${locale==='en'?'Project news and release digests':'项目动态与更新导读'}</span></a><a href="/guides?lang=${locale}"><strong>${locale==='en'?'New to Linux?':'第一次使用 Linux？'} ↗</strong><span>${locale==='en'?'Six steps into official docs':'六步起步，连接官方文档'}</span></a><a href="/distros?lang=${locale}"><strong>${locale==='en'?'Distributions':'发行版导航'} ↗</strong><span>${locale==='en'?'Find official help for your system':'找到自己系统的帮助入口'}</span></a><a href="/desktops?lang=${locale}"><strong>${locale==='en'?'Desktop environments':'桌面环境图鉴'} ↗</strong><span>${locale==='en'?'Compare GNOME, Plasma and more':'比较 GNOME、Plasma 等体验'}</span></a><a href="/updates?lang=${locale}"><strong>${locale==='en'?'Updates & corrections':'更新与纠错'} ↗</strong><span>${locale==='en'?'Report outdated versions with evidence':'报告落后版本与错误来源'}</span></a></div>`);
 if(!root.querySelector('.catalog-layout'))hero.insertAdjacentHTML('afterend','<div class="category-strip">'+cats.map(c=>`<a class="tag" href="/?category=${encodeURIComponent(c.slug)}">${esc(c.name)}</a>`).join('')+'</div>');
 const news=await api('/api/v1/content?kind=news');root.insertAdjacentHTML('beforeend','<section class="home-news"><div class="row spread"><h2>'+t('catalogNews')+'</h2><a href="/news?lang='+locale+'">'+(en?'Browse all news':'按日期浏览全部')+' →</a></div><div class="grid">'+news.items.slice(0,3).map(card).join('')+'</div></section>');
}
export async function enrichApplication(root,a){
 attachActions(root,{kind:'app',slug:a.slug,title:a.name});
 const m=await api('/api/v1/applications/'+encodeURIComponent(a.slug)+'/metadata');if(!m)return;
 const support={native:t('native'),'official-web':t('officialWeb'),compatibility:t('compatibility'),unavailable:t('unavailable')}[m.supportLevel]||m.supportLevel;const note=localizedText(m.platformNotes?.[locale]);
 const side=root.querySelector('aside .panel');side.insertAdjacentHTML('beforeend',`<hr><strong>${t('support')}</strong><br><span class="tag support-badge">${esc(support)}</span>${note?`<p class="muted">${esc(note)}</p>`:''}<p>${t('developer')}：${esc(localizedText(m.developer,en?'See source':'见来源'))}</p><p class="muted">${t('checked')}：${date(m.checkedAt)}</p><a href="${esc(safeUrl(m.sourceUrl))}" target="_blank" rel="noopener noreferrer">${t('metadata')}</a><details><summary>${locale==='en'?'Source license information':'来源许可证信息'}</summary><p class="prose">${esc(localizedText(m.licenseDetail,'See the original source for license terms.'))}</p></details>`);
if(m.screenshots.length){root.querySelector('.detail article').insertAdjacentHTML('afterbegin',gallery(m.screenshots,a.name)+'<p class="muted media-note">'+(locale==='en'?'Product media is for interface identification; appearance may vary by version.':'产品资料图仅用于识别软件及界面，实际外观可能随版本变化。')+'</p>');bindGalleries(root)}attachUpdateReport(root,a)
}

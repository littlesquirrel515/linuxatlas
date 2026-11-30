import {locale,containsHan} from '/i18n.js';
export const esc=v=>String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
export const safeUrl=u=>{if(!u)return'';try{const a=new URL(u,location.origin);return ['https:','http:'].includes(a.protocol)?a.href:''}catch{return ''}};
export const icon=a=>safeUrl(a.iconUrl)?`<img class="icon" src="${esc(safeUrl(a.iconUrl))}" alt="" loading="lazy" referrerpolicy="no-referrer">`:`<span class="icon">${esc(a.name?.slice(0,1).toUpperCase())}</span>`;
const engagementStyle=document.createElement('link');engagementStyle.rel='stylesheet';engagementStyle.href='/engagement.css';document.head.append(engagementStyle);
let token;
export async function csrf(){token=(await api('/api/v1/auth/csrf')).token;}
export async function api(url,options={}){
 if(url.startsWith('/api/v1/')){const u=new URL(url,location.origin);if(!u.searchParams.has('lang'))u.searchParams.set('lang',locale);url=u.pathname+u.search;}
 const mut=options.method&&options.method!=='GET';if(mut&&!token)await csrf();
 const res=await fetch(url,{...options,headers:{...(options.body?{'Content-Type':'application/json'}:{}),...(mut?{'X-CSRF-TOKEN':token}:{}),...options.headers},credentials:'same-origin'});
 if(!res.ok){let body;try{body=await res.json()}catch{}const english=locale==='en'&&!location.pathname.startsWith('/admin');
 const messages={400:'Check the information you entered and try again.',401:'Sign in or check your username and password.',403:'You do not have permission to do this.',404:'This item could not be found.',405:'This action is unavailable.',409:'The record changed. Refresh and try again.',429:'Too many attempts. Try again later.'};
 const fallback=english?(messages[res.status]||'The request failed. Please try again.'):(res.status===401?'请登录，或检查用户名与密码。':res.status===429?'尝试过于频繁，请一分钟后重试。':'请求失败，请稍后重试。');
 const e=new Error(body?.title&&(!english||!containsHan(body.title))?body.title:fallback);e.status=res.status;throw e;}return res.status===204?null:res.json();
}

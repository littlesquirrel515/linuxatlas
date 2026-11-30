const stored=localStorage.getItem('atlas.theme');
const preferred=matchMedia('(prefers-color-scheme: dark)').matches?'dark':'light';
export function applyTheme(value=stored||preferred){document.documentElement.dataset.theme=value;document.documentElement.style.colorScheme=value;return value}
export function themeButton(){const button=document.createElement('button');button.type='button';button.className='theme-toggle secondary';const en=document.documentElement.lang==='en';const draw=()=>button.textContent=document.documentElement.dataset.theme==='dark'?(en?'☀ Light':'☀ 浅色'):(en?'☾ Dark':'☾ 深色');button.onclick=()=>{const next=document.documentElement.dataset.theme==='dark'?'light':'dark';localStorage.setItem('atlas.theme',next);applyTheme(next);draw()};draw();return button}
applyTheme();

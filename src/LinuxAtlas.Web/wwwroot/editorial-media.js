import {esc, safeUrl} from '/shared.js';
import {locale} from '/i18n.js';

const en = locale === 'en';
const imageDirectory = '/media/editorial/';
const illustration = (name, zh, english) => ({
    url: imageDirectory + name + '.webp',
    alt: en ? english : zh,
    credit: en ? 'AI-generated illustration · Linux Atlas' : 'AI 生成示意图 · Linux Atlas'
});
const reference = (url, zh, english, credit, source) => ({url, alt: en ? english : zh, credit, source});

const guides = {
    'choose-distro': illustration('choose-distro', '笔记本电脑与用来比较选项的三张色卡', 'A laptop and three swatch cards laid out for comparison'),
    'verify-iso': illustration('verify-iso', '手持 USB 闪存盘，背景是检查文件的终端窗口', 'A USB drive held in front of a terminal window'),
    'backup-first': illustration('backup-first', '用数据线把便携式固态硬盘接到笔记本电脑', 'A portable SSD being plugged into a laptop'),
    'install-apps': illustration('install-apps', '软件中心示意界面，包含搜索栏和应用卡片', 'An illustrated software center with search and app tiles'),
    'drivers-language': illustration('drivers-language', '桌上摆有键盘、USB 无线网卡和耳机', 'A keyboard, USB wireless adapter and headphones'),
    'ask-for-help': illustration('ask-for-help', '在笔记本电脑和纸质笔记之间整理排障信息', 'A person collecting troubleshooting notes beside a laptop')
};

const mint = reference('/media/distros/mint-desktop-1.jpg', 'Linux Mint 桌面参考图', 'Linux Mint desktop reference', en ? 'Desktop reference · Linux Mint' : '桌面参考图 · Linux Mint', 'https://www.linuxmint.com/screenshots.php');
const ubuntu = reference('/media/distros/ubuntu-desktop.jpeg', 'Ubuntu 桌面参考图', 'Ubuntu desktop reference', en ? 'Desktop reference · Ubuntu' : '桌面参考图 · Ubuntu', 'https://ubuntu.com/desktop');
const plasma = reference('https://kde.org/announcements/plasma/6/6.7.0/fullscreen_with_apps.png', 'KDE Plasma 桌面参考图', 'KDE Plasma desktop reference', en ? 'Desktop reference · KDE' : '桌面参考图 · KDE', 'https://kde.org/plasma-desktop/');
const community = illustration('atlas-community', '几位用户围坐在工作台前讨论笔记本电脑上的内容', 'Linux users working together around a table');

const news = {
    'raspberry-pi-os-daily-images-2026-11': reference('/media/editorial/raspberry-pi-5.webp', 'Raspberry Pi 5 单板电脑', 'Raspberry Pi 5 single-board computer', 'LeGeekLinux · CC0', 'https://commons.wikimedia.org/wiki/File:Raspberry-Pi_5.jpg'),
    'linux-kernel-7-3-7-stable-2026-11': illustration('atlas-kernel', '主板和处理器近景', 'Close-up of a motherboard and processor'),
    'kde-plasma-6-9-emoji-keyboard-2026-11': reference('https://blogs.kde.org/2026/11/28/this-week-in-plasma-emoji-on-screen-keyboard/emoji-keyboard-desktop.png', 'Plasma 桌面上的屏幕表情键盘', 'Plasma emoji picker on the desktop on-screen keyboard', 'KDE Blogs', 'https://blogs.kde.org/2026/11/28/this-week-in-plasma-emoji-on-screen-keyboard/'),
    'gnome-week-276-gaphor-pdf-editor': reference('https://thisweek.gnome.org/_astro/ce20025ffbc75ff7bb90485b302b3506f4b50d072126382145399160832_Gaphorscreenshot.4cA6ydDy_Z1TAiM.webp', 'Gaphor 的时序图编辑界面', 'A sequence diagram in Gaphor', 'This Week in GNOME · Gaphor', 'https://thisweek.gnome.org/posts/2026/11/twig-276/'),
    'linux-mint-27-adrien-beta-2026-11': mint,
    'ubuntu-27-04-tenacious-snapshot-1': ubuntu,
    'bleachbit-604-maintenance-release': reference('https://dl.flathub.org/media/org/bleachbit/BleachBit/d7c1afb3a4bc0128aa9f357ce5c5d94c/screenshots/image-1_orig.png', 'BleachBit 的 Linux 界面参考图', 'BleachBit interface on Linux', en ? 'Interface reference · BleachBit on Flathub' : '界面参考图 · BleachBit / Flathub', 'https://flathub.org/apps/org.bleachbit.BleachBit'),
    'gimp-august-2026': reference('https://dl.flathub.org/media/org/gimp/GIMP/ab48223ba11e3bad9493fcda45e9ac04/screenshots/image-1_1248x702@1.png', 'GIMP 图像编辑器界面参考图', 'GIMP image editor interface reference', en ? 'Interface reference · GIMP on Flathub' : '界面参考图 · GIMP / Flathub', 'https://flathub.org/apps/org.gimp.GIMP'),
    'mint-july-2026': mint,
    'kde-gear-2608': plasma,
    'plasma-674': plasma
};

export const siteImages = {
    catalog: illustration('atlas-home', '打开 Linux 桌面的笔记本电脑和键盘', 'A laptop running a Linux desktop next to a keyboard'),
    news: illustration('atlas-newsroom', '桌上的笔记本电脑、咖啡和采访笔记', 'A laptop, coffee and notes on a newsroom desk'),
    community
};

export function editorialImage(content) {
    if (content.kind === 'guide') return guides[content.slug];
    if (content.kind === 'news') return news[content.slug];
    if (content.kind === 'distro' && content.slug === 'arch') {
        return reference('https://upload.wikimedia.org/wikipedia/commons/c/cd/Arch_Linux_screenshot%2C_12.06.2024.png',
            '一套使用 KDE Plasma 的 Arch Linux 安装', 'One Arch Linux installation running KDE Plasma',
            en ? 'Example installation · Wikimedia Commons · GPL-2.0-or-later' : '桌面安装示例 · Wikimedia Commons · GPL-2.0 或更新版本',
            'https://commons.wikimedia.org/wiki/File:Arch_Linux_screenshot,_12.06.2024.png');
    }
    if (content.kind === 'page' && content.slug === 'join') return community;
    if (content.kind === 'page' && content.slug === 'about') return siteImages.catalog;
}

export function mediaImage(media, decorative = false) {
    const url = safeUrl(media?.url);
    if (!url) return '';
    return `<img src="${esc(url)}" alt="${decorative ? '' : esc(media.alt)}" loading="${decorative ? 'lazy' : 'eager'}" decoding="async" referrerpolicy="no-referrer">`;
}

export function mediaFigure(media, className = '') {
    if (!media) return '';
    const credit = media.source
        ? `<a href="${esc(safeUrl(media.source))}" target="_blank" rel="noopener noreferrer">${esc(media.credit)}</a>`
        : esc(media.credit);
    return `<figure class="editorial-media ${className}">${mediaImage(media)}<figcaption>${credit}</figcaption></figure>`;
}

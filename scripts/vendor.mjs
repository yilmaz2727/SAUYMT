import { mkdir, copyFile, cp } from 'node:fs/promises';
const root = 'src/SAUYMT.Web/wwwroot/lib';
await mkdir(root, { recursive: true });
for (const [source, destination] of [
  ['bootstrap/dist/css/bootstrap.min.css', 'bootstrap.min.css'],
  ['bootstrap/dist/js/bootstrap.bundle.min.js', 'bootstrap.bundle.min.js'],
  ['fullcalendar/index.global.min.js', 'fullcalendar.min.js'],
  ['@microsoft/signalr/dist/browser/signalr.min.js', 'signalr.min.js'],
  ['bootstrap/LICENSE', 'bootstrap.LICENSE'],
  ['bootstrap-icons/LICENSE', 'bootstrap-icons.LICENSE'],
  ['fullcalendar/LICENSE.md', 'fullcalendar.LICENSE.md'],
  ['@microsoft/signalr/README.md', 'signalr.README.md']
]) await copyFile(`node_modules/${source}`, `${root}/${destination}`);
await cp('node_modules/bootstrap-icons/font', `${root}/icons`, { recursive: true });
console.log('Pinned client assets copied to wwwroot/lib.');

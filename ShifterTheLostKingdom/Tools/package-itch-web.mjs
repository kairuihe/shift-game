// node Tools/package-itch-web.mjs <Unity Web build> <new staging directory>
import { cp, mkdir, readFile, readdir, writeFile } from 'node:fs/promises';
import { join, relative, resolve, sep } from 'node:path';
import { brotliDecompressSync } from 'node:zlib';

const [sourceArg, stageArg] = process.argv.slice(2);
if (!sourceArg || !stageArg) throw new Error('Specify the Unity Web build and a new staging directory.');
const source = resolve(sourceArg);
const stage = resolve(stageArg);
if (stage === source || stage.startsWith(source + sep)) throw new Error('Stage outside the Unity build.');

const files = await readdir(join(source, 'Build'));
const dataFiles = files.filter(name => name.endsWith('.data.unityweb'));
if (dataFiles.length !== 1) throw new Error('Expected one Brotli-compressed Unity data file.');
const dataPath = join(source, 'Build', dataFiles[0]);
const data = brotliDecompressSync(await readFile(dataPath));
if (!data.subarray(0, 16).equals(Buffer.from('UnityWebData1.0\0'))) throw new Error('Invalid Unity data signature.');

let html = await readFile(join(source, 'index.html'), 'utf8');
const onLoad = 'script.onload = () => {';
const start = 'createUnityInstance(canvas, config, (progress) => {';
if (!html.includes(onLoad) || !html.includes(start)) throw new Error('Unsupported Unity Web template.');
await mkdir(stage);
await cp(source, stage, { recursive: true, filter: path => path !== dataPath });

const chunkSize = 4 * 1024 * 1024;
const pieces = [];
for (let offset = 0; offset < data.length; offset += chunkSize) {
  const name = 'data-' + String(pieces.length).padStart(2, '0') + '.bin';
  const bytes = data.subarray(offset, offset + chunkSize);
  const partPath = join(stage, 'Build', name);
  await writeFile(partPath, bytes);
  pieces.push([relative(stage, partPath).split(sep).join('/'), bytes.length]);
}

// Static hosts can serve each piece independently, with or without HTTP compression.
// Keep Unity's compiled engine and the uncompressed data stream byte-for-byte intact.
const loadData = `script.onload = async () => {
        const pieces = ${JSON.stringify(pieces)};
        const buffers = [];
        const bar = document.querySelector('#unity-progress-bar-full');
        let dataUrl;
        async function readPiece([url, size], cache = 'default') {
          try {
            const response = await fetch(url, {cache});
            if (!response.ok) throw new Error('HTTP ' + response.status + ' for ' + url);
            const bytes = await response.arrayBuffer();
            if (bytes.byteLength !== size) throw new Error('Incomplete game data in ' + url);
            return bytes;
          } catch (error) {
            if (cache === 'reload') throw error;
            return readPiece([url, size], 'reload');
          }
        }
        try {
          for (let index = 0; index < pieces.length; index += 4) {
            buffers.push(...await Promise.all(pieces.slice(index, index + 4).map(piece => readPiece(piece))));
            bar.style.width = (70 * buffers.length / pieces.length) + '%';
          }
          dataUrl = URL.createObjectURL(new Blob(buffers, {type: 'application/octet-stream'}));
          config.dataUrl = dataUrl;
          config.cacheControl = url => /\\.bundle(?:$|[?#])/.test(url) ? 'must-revalidate' : 'no-store';
          buffers.length = 0;
          const instance = await createUnityInstance(canvas, config, progress => {
            bar.style.width = (70 + 30 * progress) + '%';
          });
          document.querySelector('#unity-loading-bar').style.display = 'none';
          document.querySelector('#unity-fullscreen-button').onclick = () => instance.SetFullscreen(1);
        } catch (error) {
          console.error(error);
          unityShowBanner('The game could not load. Please reload the page to try again.', 'error');
        } finally {
          if (dataUrl) URL.revokeObjectURL(dataUrl);
        }
      };
      `;
const from = html.indexOf(onLoad);
const to = html.indexOf('document.body.appendChild(script);', from);
if (to < 0) throw new Error('Unity loader insertion point missing.');
html = html.slice(0, from) + loadData + html.slice(to);
await writeFile(join(stage, 'index.html'), html);
console.log(`Staged ${pieces.length} pieces with ${data.length} bytes of Unity data.`);

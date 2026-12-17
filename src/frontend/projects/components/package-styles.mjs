// Keep local imports pointed at the canonical styles. Ship the same files in the package.
import { copyFile, mkdir, readFile, writeFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';
const base = '../../../../docs/design-system/';
const dest = '../../dist/components';
const styles = (await readFile('styles.css', 'utf8')).replaceAll(base, './');
const files = [...styles.matchAll(/@import '\.\/(.*?)'/g)].map((match) => match[1]);
for (const file of [
  ...files,
  'assets/fonts/inter-tight.woff2',
  'assets/fonts/inter-tight-OFL.txt',
  'assets/fonts/inter.woff2',
  'assets/fonts/inter-OFL.txt',
  'assets/fonts/jetbrains-mono.woff2',
  'assets/fonts/jetbrains-mono-OFL.txt',
  'assets/LICENSE-lucide.txt',
]) {
  await mkdir(dirname(join(dest, file)), { recursive: true });
  await copyFile(join(base, file), join(dest, file));
}
await writeFile(join(dest, 'styles.css'), styles);

// Copies the pipeline outputs into web/public/data so the Vite dev server and
// the production build serve them as static files. Never fabricates data: if
// pipeline/out is missing, it exits 1 and tells the developer to run the
// pipeline first.
import { copyFileSync, existsSync, mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const webRoot = dirname(dirname(fileURLToPath(import.meta.url)));
const repoRoot = dirname(webRoot);
const pipelineOut = join(repoRoot, 'pipeline', 'out');
const publicData = join(webRoot, 'public', 'data');

if (!existsSync(pipelineOut)) {
    console.error(
        'pipeline/out is missing. Run the pipeline first:\n' +
        '  dotnet run --project pipeline/src/HexBG.Pipeline -- run'
    );
    process.exit(1);
}

mkdirSync(join(publicData, 'admin'), { recursive: true });
mkdirSync(join(publicData, 'lenses'), { recursive: true });

copyFileSync(join(repoRoot, 'pipeline', 'manifest.json'), join(publicData, 'manifest.json'));

for (const file of ['hexgrid.geojson', 'spine.json', 'summary.json']) {
    copyFileSync(join(pipelineOut, file), join(publicData, file));
}

for (const file of readdirSync(join(pipelineOut, 'admin'))) {
    if (file.endsWith('.geojson')) {
        copyFileSync(join(pipelineOut, 'admin', file), join(publicData, 'admin', file));
    }
}

const lensesSrc = join(pipelineOut, 'lenses');
const lensFiles = existsSync(lensesSrc)
    ? readdirSync(lensesSrc).filter((file) => file.endsWith('.json'))
    : [];
const lensIndex = lensFiles.map((file) => {
    const lens = JSON.parse(readFileSync(join(lensesSrc, file), 'utf8'));
    const { values, ...metadata } = lens;
    void values;
    return metadata;
});
writeFileSync(join(publicData, 'lenses', 'index.json'), JSON.stringify(lensIndex, null, 2) + '\n');

for (const file of lensFiles) {
    copyFileSync(join(lensesSrc, file), join(publicData, 'lenses', file));
}

console.log(`collect-data: copied manifest, grid, spine, summary, admin, ${lensFiles.length} lens file(s) to public/data`);

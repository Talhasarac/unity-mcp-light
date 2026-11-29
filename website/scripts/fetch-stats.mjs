const PKG = 'mcpforunityserver';
const REPO = 'CoplayDev/unity-mcp';
const GH = 'https://api.github.com';

export function normalizePypiRecent(recent) {
  if (recent == null) {
    return { lastDay: null, lastWeek: null, lastMonth: null, unavailable: true };
  }
  const d = (recent && recent.data) || {};
  return { lastDay: d.last_day ?? 0, lastWeek: d.last_week ?? 0, lastMonth: d.last_month ?? 0 };
}

export function buildStats({ recent, repo = null, clones = null, views = null, generatedAt }) {
  return {
    generatedAt,
    github: {
      stars: repo?.stargazers_count ?? null,
      forks: repo?.forks_count ?? null,
      uniqueCloners14d: clones?.uniques ?? null,
      uniqueViewers14d: views?.uniques ?? null,
    },
    pypi: normalizePypiRecent(recent),
  };
}

export function renderSummary(stats) {
  const g = stats.github, p = stats.pypi;
  const n = (x) => (x == null ? '—' : Number(x).toLocaleString('en-US'));
  const trafficMissing = g.uniqueCloners14d == null && g.uniqueViewers14d == null;
  return [
    '## MCP for Unity — adoption (maintainer-only)',
    `_generated ${stats.generatedAt}_`,
    '',
    '### Real-user signals (the honest ones)',
    '| Signal | Value | Reads as |',
    '| --- | ---: | --- |',
    `| Unique repo cloners (14d) | ${n(g.uniqueCloners14d)} | developers actually pulling the code |`,
    `| Unique repo viewers (14d) | ${n(g.uniqueViewers14d)} | distinct repo visitors |`,
    `| GitHub stars | ${n(g.stars)} | real accounts interested |`,
    `| GitHub forks | ${n(g.forks)} | |`,
    ...(trafficMissing
      ? ['', '> Cloners/viewers are blank: the workflow needs a maintainer PAT with **Administration: read** (`STATS_GITHUB_TOKEN`). See the external-analytics doc.']
      : []),
    '',
    '### Reach proxy (inflated — NOT a user count)',
    '| Window | PyPI downloads |',
    '| --- | ---: |',
    `| Last day | ${n(p.lastDay)} |`,
    `| Last week | ${n(p.lastWeek)} |`,
    `| Last month | ${n(p.lastMonth)} |`,
    '',
    ...(p.unavailable
      ? ['> PyPI stats are unavailable: the pypistats.org request failed. Do not treat these dashes as zero downloads.', '']
      : []),
    '> PyPI counts are install events — CI, mirrors, `uvx` re-fetches, and Docker rebuilds inflate them heavily. Treat as a trend line, not people.',
    '',
  ].join('\n');
}

async function main() {
  const get = async (url, headers) => {
    try { const r = await fetch(url, { headers }); return r.ok ? await r.json() : null; } catch { return null; }
  };
  const ghToken = process.env.STATS_GITHUB_TOKEN || process.env.GITHUB_TOKEN;
  const ghHeaders = {
    'User-Agent': 'mcp-for-unity-stats',
    Accept: 'application/vnd.github+json',
    ...(ghToken ? { Authorization: `Bearer ${ghToken}` } : {}),
  };

  const recent = await get(`https://pypistats.org/api/packages/${PKG}/recent`, { Accept: 'application/json' });
  const repo = await get(`${GH}/repos/${REPO}`, ghHeaders);
  const clones = await get(`${GH}/repos/${REPO}/traffic/clones`, ghHeaders);
  const views = await get(`${GH}/repos/${REPO}/traffic/views`, ghHeaders);

  const stats = buildStats({ recent, repo, clones, views, generatedAt: new Date().toISOString() });
  process.stdout.write(renderSummary(stats));
}

import { fileURLToPath } from 'node:url';
if (process.argv[1] === fileURLToPath(import.meta.url)) {
  main().catch((e) => { console.error(e); process.exit(1); });
}

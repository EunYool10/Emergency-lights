import { readFile, writeFile } from 'node:fs/promises';

const repo = process.env.GITHUB_REPOSITORY || 'EunYool10/Emergency-lights';
const headers = { Accept: 'application/vnd.github+json', 'User-Agent': 'contributors-sync' };
if (process.env.GITHUB_TOKEN) headers.Authorization = `Bearer ${process.env.GITHUB_TOKEN}`;

const counts = new Map();
for (let page = 1; ; page++) {
  const response = await fetch(`https://api.github.com/repos/${repo}/commits?per_page=100&page=${page}`, { headers });
  if (!response.ok) throw new Error(`GitHub API returned ${response.status}`);
  const batch = await response.json();
  for (const commit of batch) {
    const login = commit.author?.login;
    if (login) counts.set(login, (counts.get(login) || 0) + 1);
  }
  if (batch.length < 100) break;
}

const contributors = [...counts].sort(([a, x], [b, y]) => y - x || a.localeCompare(b));
const rows = contributors.map(([login, count]) => `| [@${login}](https://github.com/${encodeURIComponent(login)}) | ${count} |`);
const table = ['| 계정 | 커밋 수 |', '| --- | ---: |', ...rows].join('\n');
await writeFile('CONTRIBUTORS.md', '# 기여자\n\n기본 브랜치의 GitHub 커밋 작성자 목록입니다. GitHub Actions가 자동으로 갱신합니다.\n\n' + table + '\n', 'utf8');

const start = '<!-- contributors:start -->';
const end = '<!-- contributors:end -->';
const section = `${start}\n## 기여자\n\n${table}\n\n[전체 기여자 목록](CONTRIBUTORS.md)\n${end}`;
const readme = await readFile('README.md', 'utf8');
const startIndex = readme.indexOf(start);
const endIndex = readme.indexOf(end);
if ((startIndex < 0) !== (endIndex < 0) || (startIndex >= 0 && endIndex < startIndex)) {
  throw new Error('README contributor markers are incomplete');
}
const updated = startIndex < 0
  ? readme.trimEnd() + '\n\n' + section + '\n'
  : readme.slice(0, startIndex) + section + readme.slice(endIndex + end.length);
await writeFile('README.md', updated, 'utf8');

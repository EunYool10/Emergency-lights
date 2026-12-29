import { writeFile } from 'node:fs/promises';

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
const lines = [
  '# 기여자', '', '기본 브랜치의 GitHub 커밋 작성자 목록입니다. GitHub Actions가 자동으로 갱신합니다.', '',
  '| 계정 | 커밋 수 |', '| --- | ---: |',
  ...contributors.map(([login, count]) => `| [@${login}](https://github.com/${encodeURIComponent(login)}) | ${count} |`),
];
await writeFile('CONTRIBUTORS.md', lines.join('\n') + '\n', 'utf8');
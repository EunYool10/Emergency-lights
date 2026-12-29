import { writeFile } from 'node:fs/promises';

const repo = process.env.GITHUB_REPOSITORY || 'EunYool10/Emergency-lights';
const headers = { Accept: 'application/vnd.github+json', 'User-Agent': 'contributors-sync' };
if (process.env.GITHUB_TOKEN) headers.Authorization = `Bearer ${process.env.GITHUB_TOKEN}`;

const contributors = [];
for (let page = 1; ; page++) {
  const response = await fetch(`https://api.github.com/repos/${repo}/contributors?per_page=100&page=${page}`, { headers });
  if (!response.ok) throw new Error(`GitHub API returned ${response.status}`);
  const batch = await response.json();
  contributors.push(...batch.filter(item => item.login));
  if (batch.length < 100) break;
}

const lines = [
  '# 기여자', '', 'GitHub에 기록된 커밋 기여자 목록입니다. GitHub Actions가 자동으로 갱신합니다.', '',
  '| 계정 | 커밋 기여 수 |', '| --- | ---: |',
  ...contributors.map(({ login, contributions }) => `| [@${login}](https://github.com/${login}) | ${contributions} |`),
];
await writeFile('CONTRIBUTORS.md', lines.join('\n') + '\n', 'utf8');

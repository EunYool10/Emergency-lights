import { readFile, writeFile } from 'node:fs/promises';
import { pathToFileURL } from 'node:url';

const repo = process.env.GITHUB_REPOSITORY || 'EunYool10/Emergency-lights';
const token = process.env.GITHUB_TOKEN;
const headers = { Accept: 'application/vnd.github+json', 'User-Agent': 'contributors-sync' };
if (token) headers.Authorization = `Bearer ${token}`;

// 커밋 하나의 작성자와 공동 작성자(Co-authored-by) 계정을 중복 없이 돌려준다.
// authors: GraphQL Commit.authors.nodes 형식의 [{ email, user: { login } | null }]
export function commitLogins(authorLogin, authors = []) {
  const logins = new Map();
  const add = (login) => {
    if (login && !logins.has(login.toLowerCase())) logins.set(login.toLowerCase(), login);
  };
  add(authorLogin);
  for (const { email, user } of authors) {
    // 봇은 user가 비어 있으므로 GitHub noreply 주소에서 계정을 읽는다.
    add(user?.login ?? /^\d+\+(.+)@users\.noreply\.github\.com$/i.exec(email ?? '')?.[1]);
  }
  return [...logins.values()];
}

async function request(url, options = {}) {
  const response = await fetch(url, { headers, ...options });
  if (!response.ok) throw new Error(`GitHub API returned ${response.status}`);
  return response.json();
}

// GraphQL은 토큰이 있어야 쓸 수 있다. 없으면 커밋 작성자만 집계한다.
async function fetchAuthors(shas) {
  if (!token || shas.length === 0) return new Map();
  const [owner, name] = repo.split('/');
  const fields = shas.map((sha, i) => `c${i}: object(oid: "${sha}") { ... on Commit { authors(first: 20) { nodes { email user { login } } } } }`);
  const query = `query($owner: String!, $name: String!) { repository(owner: $owner, name: $name) { ${fields.join(' ')} } }`;
  const { data, errors } = await request('https://api.github.com/graphql', {
    method: 'POST',
    body: JSON.stringify({ query, variables: { owner, name } }),
  });
  if (errors) throw new Error(`GitHub GraphQL: ${errors[0].message}`);
  return new Map(shas.map((sha, i) => [sha, data.repository[`c${i}`]?.authors.nodes ?? []]));
}

async function main() {
  const counts = new Map();
  for (let page = 1; ; page++) {
    const batch = await request(`https://api.github.com/repos/${repo}/commits?per_page=100&page=${page}`);
    const authors = await fetchAuthors(batch.map((commit) => commit.sha));
    for (const commit of batch) {
      for (const login of commitLogins(commit.author?.login, authors.get(commit.sha))) {
        counts.set(login, (counts.get(login) || 0) + 1);
      }
    }
    if (batch.length < 100) break;
  }

  const contributors = [...counts].sort(([a, x], [b, y]) => y - x || a.localeCompare(b));
  const rows = contributors.map(([login, count]) => `| [@${login}](https://github.com/${encodeURIComponent(login)}) | ${count} |`);
  const table = ['| 계정 | 커밋 수 |', '| --- | ---: |', ...rows].join('\n');
  await writeFile('CONTRIBUTORS.md', '# 기여자\n\n기본 브랜치의 GitHub 커밋 작성자와 공동 작성자 목록입니다. GitHub Actions가 자동으로 갱신합니다.\n\n' + table + '\n', 'utf8');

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
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) await main();

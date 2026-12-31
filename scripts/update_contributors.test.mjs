import test from 'node:test';
import assert from 'node:assert/strict';
import { commitLogins } from './update_contributors.mjs';

test('작성자만 있는 커밋을 처리한다', () => {
  assert.deepEqual(commitLogins('alice'), ['alice']);
});

test('로그인이 있는 공동 작성자를 포함한다', () => {
  assert.deepEqual(commitLogins('alice', [
    { email: 'bob@example.com', user: { login: 'bob' } },
  ]), ['alice', 'bob']);
});

test('noreply 이메일에서 봇 로그인을 찾는다', () => {
  assert.deepEqual(commitLogins('alice', [
    { email: '12345+dependabot[bot]@users.noreply.github.com', user: null },
  ]), ['alice', 'dependabot[bot]']);
});

test('로그인 대소문자를 구분하지 않고 중복을 제거한다', () => {
  assert.deepEqual(commitLogins('Alice', [
    { email: 'alice@example.com', user: { login: 'alice' } },
    { email: 'ALICE@example.com', user: { login: 'ALICE' } },
  ]), ['Alice']);
});

test('작성자가 null이어도 공동 작성자를 포함한다', () => {
  assert.deepEqual(commitLogins(null, [
    { email: 'bob@example.com', user: { login: 'bob' } },
  ]), ['bob']);
});

test('알 수 없는 이메일은 무시한다', () => {
  assert.deepEqual(commitLogins(null, [
    { email: 'unknown@example.com', user: null },
  ]), []);
});

// L2-087: every change raises the version in VERSION.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { compareVersions, nextVersion, parseVersion } from '../versioning.mjs';

test('L2-087 VERSION holds a version such as 1.2.3', () => {
  assert.ok(parseVersion(readFileSync(new URL('../../VERSION', import.meta.url), 'utf8')));
});

test('L2-087 a change that did not raise the version raises the patch of main', () => {
  assert.equal(nextVersion('0.1.4', '0.1.4'), '0.1.5');
  assert.equal(nextVersion('0.1.4', '0.1.2'), '0.1.5');
  assert.equal(nextVersion('0.1.9', 'not a version'), '0.1.10');
});

test('L2-087 a change that raised the version keeps it', () => {
  assert.equal(nextVersion('0.1.4', '0.1.5'), '0.1.5');
  assert.equal(nextVersion('0.1.4', '0.2.0'), '0.2.0');
  assert.equal(nextVersion('0.1.4', '1.0.0'), '1.0.0');
});

test('L2-087 main without VERSION counts as 0.0.0', () => {
  assert.equal(nextVersion('', '0.1.1'), '0.1.1');
  assert.equal(nextVersion(null, null), '0.0.1');
});

test('L2-087 versions compare by number, not as text', () => {
  assert.ok(compareVersions('0.1.10', '0.1.9') > 0);
  assert.ok(compareVersions('1.0.0', '0.99.99') > 0);
  assert.equal(compareVersions('2.3.4', '2.3.4'), 0);
  assert.equal(parseVersion('1.2'), null);
});

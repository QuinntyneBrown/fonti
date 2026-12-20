// The version in VERSION (L2-087): what it is, and what a change makes it. ship.mjs raises it for
// every change that reaches main, and the backend build reads it, so Fonti shows the version it was built at.

const FORM = /^(\d+)\.(\d+)\.(\d+)$/;

/** The three numbers of a version such as 1.2.3, or null for anything else. */
export function parseVersion(text) {
  const match = FORM.exec(String(text ?? '').trim());
  return match ? match.slice(1).map(Number) : null;
}

/** Below zero if a is older than b, zero if they are the same, above zero if a is newer. */
export function compareVersions(a, b) {
  const [x, y] = [parseVersion(a), parseVersion(b)];
  if (!x || !y) {
    throw new Error(`Not a version such as 1.2.3: ${x ? b : a}`);
  }

  return x[0] - y[0] || x[1] - y[1] || x[2] - y[2];
}

/**
 * What VERSION must say after a change to main, which says `base`: the branch's own version if it
 * already raised it, whether by a patch, a minor or a major step, or else `base` with its patch raised.
 * Main with no VERSION yet counts as 0.0.0.
 */
export function nextVersion(base, current) {
  const from = parseVersion(base) ? String(base).trim() : '0.0.0';
  if (parseVersion(current) && compareVersions(current, from) > 0) {
    return String(current).trim();
  }

  const [major, minor, patch] = parseVersion(from);
  return `${major}.${minor}.${patch + 1}`;
}

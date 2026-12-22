export interface ParsedVersion {
  major: number;
  minor: number;
  patch: number;
  prerelease: string[];
}

const SEMVER_PATTERN =
  /^(\d+)\.(\d+)\.(\d+)(?:-([0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?(?:\+[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)?$/;

export function normalizeVersion(value: string | null | undefined): string {
  return (value ?? '').trim().replace(/^v/i, '');
}

export function parseVersion(value: string | null | undefined): ParsedVersion | null {
  const match = SEMVER_PATTERN.exec(normalizeVersion(value));

  if (!match) {
    return null;
  }

  return {
    major: Number(match[1]),
    minor: Number(match[2]),
    patch: Number(match[3]),
    prerelease: match[4] ? match[4].split('.') : [],
  };
}

export function compareVersions(left: string, right: string): number | null {
  const leftVersion = parseVersion(left);
  const rightVersion = parseVersion(right);

  if (!leftVersion || !rightVersion) {
    return null;
  }

  for (const part of ['major', 'minor', 'patch'] as const) {
    if (leftVersion[part] !== rightVersion[part]) {
      return leftVersion[part] > rightVersion[part] ? 1 : -1;
    }
  }

  if (!leftVersion.prerelease.length && !rightVersion.prerelease.length) {
    return 0;
  }

  if (!leftVersion.prerelease.length) {
    return 1;
  }

  if (!rightVersion.prerelease.length) {
    return -1;
  }

  const length = Math.max(leftVersion.prerelease.length, rightVersion.prerelease.length);

  for (let index = 0; index < length; index += 1) {
    const leftIdentifier = leftVersion.prerelease[index];
    const rightIdentifier = rightVersion.prerelease[index];

    if (leftIdentifier === undefined) {
      return -1;
    }

    if (rightIdentifier === undefined) {
      return 1;
    }

    const leftIsNumeric = /^\d+$/.test(leftIdentifier);
    const rightIsNumeric = /^\d+$/.test(rightIdentifier);

    if (leftIsNumeric && rightIsNumeric) {
      const difference = Number(leftIdentifier) - Number(rightIdentifier);
      if (difference !== 0) {
        return difference > 0 ? 1 : -1;
      }
      continue;
    }

    if (leftIsNumeric) {
      return -1;
    }

    if (rightIsNumeric) {
      return 1;
    }

    if (leftIdentifier !== rightIdentifier) {
      return leftIdentifier > rightIdentifier ? 1 : -1;
    }
  }

  return 0;
}

export function isNewerVersion(latest: string, installed: string): boolean {
  const comparison = compareVersions(latest, installed);
  return comparison !== null && comparison > 0;
}

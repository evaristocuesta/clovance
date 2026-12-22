import { compareVersions, isNewerVersion, normalizeVersion, parseVersion } from './version-utils';

describe('version utils', () => {
  it('normalizes tags with a leading v and whitespace', () => {
    expect(normalizeVersion(' v1.2.0 ')).toBe('1.2.0');
    expect(normalizeVersion('V2.0.0-beta1')).toBe('2.0.0-beta1');
    expect(normalizeVersion(undefined)).toBe('');
  });

  it('parses semantic versions and rejects invalid values', () => {
    expect(parseVersion('v1.2.3-beta.1+build.5')).toEqual({
      major: 1,
      minor: 2,
      patch: 3,
      prerelease: ['beta', '1'],
    });
    expect(parseVersion('dev')).toBeNull();
    expect(parseVersion('1.2')).toBeNull();
    expect(parseVersion('1.2.3.4')).toBeNull();
  });

  it('compares major, minor and patch numbers', () => {
    expect(compareVersions('1.2.0', '1.1.9')).toBe(1);
    expect(compareVersions('1.2.0', '1.2.0')).toBe(0);
    expect(compareVersions('1.2.0', '2.0.0')).toBe(-1);
    expect(compareVersions('v1.10.0', '1.9.9')).toBe(1);
  });

  it('follows semver prerelease precedence', () => {
    expect(compareVersions('1.2.0', '1.2.0-beta1')).toBe(1);
    expect(compareVersions('1.2.0-beta1', '1.2.0')).toBe(-1);
    expect(compareVersions('1.2.0-beta1', '1.2.0-alpha1')).toBe(1);
    expect(compareVersions('1.2.0-beta.2', '1.2.0-beta.10')).toBe(-1);
    expect(compareVersions('1.2.0-alpha', '1.2.0-alpha.1')).toBe(-1);
    expect(compareVersions('1.2.0-rc.1', '1.2.0-beta.2')).toBe(1);
    expect(compareVersions('1.2.0-beta1', '1.2.0-beta1')).toBe(0);
  });

  it('returns null when either version is not valid semver', () => {
    expect(compareVersions('dev', '1.2.0')).toBeNull();
    expect(compareVersions('1.2.0', 'dev')).toBeNull();
    expect(isNewerVersion('1.2.0', 'dev')).toBe(false);
  });

  it('detects newer versions only', () => {
    expect(isNewerVersion('1.2.0', '1.1.1')).toBe(true);
    expect(isNewerVersion('1.2.0', '1.2.0')).toBe(false);
    expect(isNewerVersion('1.1.1', '1.2.0')).toBe(false);
    expect(isNewerVersion('1.2.0', '1.2.0-beta1')).toBe(true);
    expect(isNewerVersion('1.1.1', '1.2.0-beta1')).toBe(false);
  });
});

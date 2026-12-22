import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { catchError, map, Observable, of, shareReplay } from 'rxjs';
import { normalizeVersion } from '@shared/utils/version-utils';

export const APP_RELEASES_URL = 'https://github.com/evaristocuesta/clovance/releases';
export const LATEST_RELEASE_API_URL =
  'https://api.github.com/repos/evaristocuesta/clovance/releases/latest';

export const LATEST_RELEASE_CACHE_KEY = 'clovance-latest-release';
export const LATEST_RELEASE_CACHE_TTL_MS = 6 * 60 * 60 * 1000;

interface VersionInfo {
  version?: string;
}

export interface LatestReleaseInfo {
  version: string;
  url: string;
}

interface GitHubReleaseResponse {
  tag_name?: string;
  html_url?: string;
  draft?: boolean;
  prerelease?: boolean;
}

interface CachedRelease extends LatestReleaseInfo {
  fetchedAt: number;
}

@Service()
export class AppVersionService {
  private readonly http = inject(HttpClient);
  private installedVersion$?: Observable<string>;
  private latestRelease$?: Observable<LatestReleaseInfo | null>;

  getInstalledVersion(): Observable<string> {
    if (!this.installedVersion$) {
      this.installedVersion$ = this.http.get<VersionInfo>('/version.json').pipe(
        map((info) => normalizeVersion(info?.version) || 'dev'),
        catchError(() => of('dev')),
        shareReplay(1),
      );
    }

    return this.installedVersion$;
  }

  getLatestRelease(): Observable<LatestReleaseInfo | null> {
    if (!this.latestRelease$) {
      const cached = this.readCachedRelease();

      if (cached) {
        this.latestRelease$ = of(cached);
      } else {
        this.latestRelease$ = this.http
          .get<GitHubReleaseResponse>(LATEST_RELEASE_API_URL, {
            headers: { Accept: 'application/vnd.github+json' },
          })
          .pipe(
            map((release) => {
              const version = normalizeVersion(release.tag_name);

              if (!version || release.draft || release.prerelease) {
                return null;
              }

              const info: LatestReleaseInfo = {
                version,
                url: release.html_url || APP_RELEASES_URL,
              };

              this.writeCachedRelease(info);
              return info;
            }),
            catchError(() => of(null)),
            shareReplay(1),
          );
      }
    }

    return this.latestRelease$;
  }

  private readCachedRelease(): LatestReleaseInfo | null {
    try {
      const raw = globalThis.localStorage?.getItem(LATEST_RELEASE_CACHE_KEY);

      if (!raw) {
        return null;
      }

      const parsed = JSON.parse(raw) as Partial<CachedRelease>;

      if (
        !parsed.version ||
        !parsed.url ||
        typeof parsed.fetchedAt !== 'number' ||
        Date.now() - parsed.fetchedAt > LATEST_RELEASE_CACHE_TTL_MS
      ) {
        return null;
      }

      return { version: normalizeVersion(parsed.version), url: parsed.url };
    } catch {
      return null;
    }
  }

  private writeCachedRelease(info: LatestReleaseInfo): void {
    try {
      const cached: CachedRelease = { ...info, fetchedAt: Date.now() };
      globalThis.localStorage?.setItem(LATEST_RELEASE_CACHE_KEY, JSON.stringify(cached));
    } catch {
      // Storage can be unavailable (private mode/quota); the version check still works.
    }
  }
}

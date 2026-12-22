import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import {
  APP_RELEASES_URL,
  AppVersionService,
  LATEST_RELEASE_API_URL,
  LATEST_RELEASE_CACHE_KEY,
  LATEST_RELEASE_CACHE_TTL_MS,
  LatestReleaseInfo,
} from './app-version.service';

describe('AppVersionService', () => {
  let service: AppVersionService;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AppVersionService);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('loads and normalizes the installed version from version.json', () => {
    let version = '';

    service.getInstalledVersion().subscribe((value) => (version = value));

    const request = httpTesting.expectOne('/version.json');
    expect(request.request.method).toBe('GET');
    request.flush({ version: 'v1.2.0' });

    expect(version).toBe('1.2.0');
  });

  it('falls back to dev when version.json is unavailable', () => {
    let version = '';

    service.getInstalledVersion().subscribe((value) => (version = value));

    httpTesting.expectOne('/version.json').flush('missing', {
      status: 404,
      statusText: 'Not Found',
    });

    expect(version).toBe('dev');
  });

  it('loads the latest stable release and caches it in localStorage', () => {
    let release: LatestReleaseInfo | null | undefined;

    service.getLatestRelease().subscribe((value) => (release = value));

    const request = httpTesting.expectOne(LATEST_RELEASE_API_URL);
    expect(request.request.method).toBe('GET');
    expect(request.request.headers.get('Accept')).toBe('application/vnd.github+json');
    request.flush({
      tag_name: 'v1.2.0',
      html_url: 'https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0',
      draft: false,
      prerelease: false,
    });

    expect(release).toEqual({
      version: '1.2.0',
      url: 'https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0',
    });

    const cached = JSON.parse(localStorage.getItem(LATEST_RELEASE_CACHE_KEY) ?? '{}');
    expect(cached.version).toBe('1.2.0');
    expect(cached.url).toBe('https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0');
    expect(typeof cached.fetchedAt).toBe('number');
  });

  it('uses a fresh cached release without hitting GitHub', () => {
    localStorage.setItem(
      LATEST_RELEASE_CACHE_KEY,
      JSON.stringify({
        version: 'v1.2.0',
        url: 'https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0',
        fetchedAt: Date.now() - 60_000,
      }),
    );

    let release: LatestReleaseInfo | null | undefined;
    service.getLatestRelease().subscribe((value) => (release = value));

    expect(release).toEqual({
      version: '1.2.0',
      url: 'https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0',
    });
  });

  it('refetches when the cached release is expired', () => {
    localStorage.setItem(
      LATEST_RELEASE_CACHE_KEY,
      JSON.stringify({
        version: '1.1.1',
        url: APP_RELEASES_URL,
        fetchedAt: Date.now() - LATEST_RELEASE_CACHE_TTL_MS - 1,
      }),
    );

    let release: LatestReleaseInfo | null | undefined;
    service.getLatestRelease().subscribe((value) => (release = value));

    const request = httpTesting.expectOne(LATEST_RELEASE_API_URL);
    request.flush({
      tag_name: 'v1.2.0',
      html_url: 'https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0',
      draft: false,
      prerelease: false,
    });

    expect(release?.version).toBe('1.2.0');
  });

  it('falls back to the releases page when GitHub omits html_url', () => {
    let release: LatestReleaseInfo | null | undefined;
    service.getLatestRelease().subscribe((value) => (release = value));

    httpTesting.expectOne(LATEST_RELEASE_API_URL).flush({
      tag_name: 'v1.2.0',
      draft: false,
      prerelease: false,
    });

    expect(release).toEqual({ version: '1.2.0', url: APP_RELEASES_URL });
  });

  it('returns null when the GitHub request fails and does not cache the failure', () => {
    let release: LatestReleaseInfo | null | undefined;
    service.getLatestRelease().subscribe((value) => (release = value));

    httpTesting.expectOne(LATEST_RELEASE_API_URL).flush('rate limited', {
      status: 403,
      statusText: 'Forbidden',
    });

    expect(release).toBeNull();
    expect(localStorage.getItem(LATEST_RELEASE_CACHE_KEY)).toBeNull();
  });

  it('ignores draft or prerelease responses', () => {
    let release: LatestReleaseInfo | null | undefined;
    service.getLatestRelease().subscribe((value) => (release = value));

    httpTesting.expectOne(LATEST_RELEASE_API_URL).flush({
      tag_name: 'v2.0.0-beta1',
      html_url: 'https://github.com/evaristocuesta/clovance/releases/tag/v2.0.0-beta1',
      draft: false,
      prerelease: true,
    });

    expect(release).toBeNull();
    expect(localStorage.getItem(LATEST_RELEASE_CACHE_KEY)).toBeNull();
  });

  it('shares one installed version request between subscribers', () => {
    let first = '';
    let second = '';

    service.getInstalledVersion().subscribe((value) => (first = value));
    service.getInstalledVersion().subscribe((value) => (second = value));

    httpTesting.expectOne('/version.json').flush({ version: '1.2.0' });

    expect(first).toBe('1.2.0');
    expect(second).toBe('1.2.0');
  });
});

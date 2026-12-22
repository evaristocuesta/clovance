import { provideHttpClient } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { of } from 'rxjs';

import { provideTestTransloco } from '@testing/test-transloco';
import { AppVersionService, LatestReleaseInfo } from '@core/services/app-version.service';
import { MainLayout } from './main-layout';

describe('MainLayout', () => {
  let component: MainLayout;
  let fixture: ComponentFixture<MainLayout>;
  let getInstalledVersion: ReturnType<typeof vi.fn>;
  let getLatestRelease: ReturnType<typeof vi.fn>;

  const configure = async (installed: string, latest: LatestReleaseInfo | null) => {
    getInstalledVersion = vi.fn().mockReturnValue(of(installed));
    getLatestRelease = vi.fn().mockReturnValue(of(latest));

    await TestBed.configureTestingModule({
      imports: [MainLayout],
      providers: [
        provideHttpClient(),
        provideRouter([]),
        provideTestTransloco(),
        {
          provide: AppVersionService,
          useValue: { getInstalledVersion, getLatestRelease },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(MainLayout);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };

  it('renders the sidebar footer links with the installed version', async () => {
    await configure('1.1.1', null);

    const links = Array.from(
      fixture.nativeElement.querySelectorAll('footer a') as NodeListOf<HTMLAnchorElement>,
    );
    const clovanceLink = links.find((link) => link.textContent?.trim() === 'clovance')!;
    const versionLink = links.find((link) => link.textContent?.trim() === 'v1.1.1')!;
    const githubLink = links.find((link) => link.textContent?.trim() === 'Star on GitHub')!;

    expect(clovanceLink.getAttribute('href')).toBe('https://evaristocuesta.github.io/clovance/');
    expect(clovanceLink.querySelector('app-logo')).not.toBeNull();
    expect(versionLink.getAttribute('href')).toBe(
      'https://github.com/evaristocuesta/clovance/releases',
    );
    expect(versionLink.getAttribute('aria-label')).toBe('Installed version 1.1.1');
    expect(githubLink.getAttribute('href')).toBe('https://github.com/evaristocuesta/clovance');
    expect(githubLink.querySelector('app-icon')).not.toBeNull();

    for (const link of [clovanceLink, versionLink, githubLink]) {
      expect(link.getAttribute('target')).toBe('_blank');
      expect(link.getAttribute('rel')).toBe('noopener noreferrer');
    }

    expect(fixture.nativeElement.textContent).toContain(
      'Free, self-hosted and licensed under Apache 2.0.',
    );
    expect(fixture.nativeElement.textContent).not.toContain('New version');
  });

  it('shows an update notice linking to the latest release when a newer version exists', async () => {
    await configure('1.1.1', {
      version: '1.2.0',
      url: 'https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0',
    });

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('New version 1.2.0 available');

    const notice = Array.from(
      fixture.nativeElement.querySelectorAll('footer a') as NodeListOf<HTMLAnchorElement>,
    ).find((link) => link.textContent?.includes('New version 1.2.0 available'))!;
    expect(notice.getAttribute('href')).toBe(
      'https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0',
    );
    expect(notice.getAttribute('target')).toBe('_blank');
    expect(notice.getAttribute('rel')).toBe('noopener noreferrer');
  });

  it('does not show an update notice when the installed version is current or newer', async () => {
    await configure('1.2.0', {
      version: '1.2.0',
      url: 'https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0',
    });

    expect(fixture.nativeElement.textContent).not.toContain('New version');
  });

  it('does not check GitHub when the installed version is not valid semver', async () => {
    await configure('dev', {
      version: '1.2.0',
      url: 'https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0',
    });

    expect(getLatestRelease).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).not.toContain('New version');
  });

  it('translates the footer version and update notice into Spanish', async () => {
    await configure('1.1.1', {
      version: '1.2.0',
      url: 'https://github.com/evaristocuesta/clovance/releases/tag/v1.2.0',
    });

    TestBed.inject(TranslocoService).setActiveLang('es');
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    const versionLink = Array.from(
      fixture.nativeElement.querySelectorAll('footer a') as NodeListOf<HTMLAnchorElement>,
    ).find((link) => link.textContent?.trim() === 'v1.1.1')!;

    expect(versionLink.getAttribute('aria-label')).toBe('Versión instalada 1.1.1');
    expect(text).toContain('Danos una estrella');
    expect(text).toContain('Nueva versión 1.2.0 disponible');
  });
});

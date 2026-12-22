import { Component, ChangeDetectionStrategy, AfterViewInit, computed, inject } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '@core/services/auth.service';
import { AppVersionService } from '@core/services/app-version.service';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { LanguageSelection } from '@shared/components/language-selection/language-selection';
import { ThemeToggle } from '@shared/components/theme-toggle/theme-toggle';
import { initFlowbite } from 'flowbite';
import instances from 'flowbite/lib/esm/dom/instances';
import { Logo } from "@shared/components/logo/logo";
import { LogoFull } from "@shared/components/logo-full/logo-full";
import { Icon } from "@shared/ui/icon/icon";
import { isNewerVersion, parseVersion } from '@shared/utils/version-utils';
import { of, switchMap } from 'rxjs';

@Component({
  selector: 'app-main-layout',
  imports: [RouterOutlet, ThemeToggle, LanguageSelection, TranslocoDirective, Logo, LogoFull, RouterLink, RouterLinkActive, Icon],
  templateUrl: './main-layout.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './main-layout.css',
})
export class MainLayout implements AfterViewInit {

  private readonly translocoService = inject(TranslocoService);
  private readonly router = inject(Router);
  private readonly appVersionService = inject(AppVersionService);

  readonly authService = inject(AuthService);

  protected readonly docsUrl = 'https://evaristocuesta.github.io/clovance/';
  protected readonly releasesUrl = 'https://github.com/evaristocuesta/clovance/releases';
  protected readonly githubUrl = 'https://github.com/evaristocuesta/clovance';

  readonly installedVersion = toSignal(this.appVersionService.getInstalledVersion(), {
    initialValue: 'dev',
  });

  private readonly latestRelease = toSignal(
    toObservable(this.installedVersion).pipe(
      switchMap((version) =>
        parseVersion(version) ? this.appVersionService.getLatestRelease() : of(null),
      ),
    ),
    { initialValue: null },
  );

  protected readonly updateAvailable = computed(() => {
    const latest = this.latestRelease();
    const installed = this.installedVersion();

    return latest && isNewerVersion(latest.version, installed) ? latest : null;
  });

  constructor() {
    // Load saved language preference
    const savedLang = localStorage.getItem('clovance-lang');
    if (savedLang && (savedLang === 'es' || savedLang === 'en')) {
      this.translocoService.setActiveLang(savedLang);
    }
  }

  ngAfterViewInit(): void {
    // Initialize Flowbite after view is rendered
    setTimeout(() => {
      initFlowbite();
    }, 100);
  }

  closeUserMenu(): void {
    instances.getInstance('Dropdown', 'dropdown')?.hide();
  }

  logout() {
    this.authService.logout().subscribe({
      next: () => {
        void this.router.navigateByUrl('/auth/login');
      },
      error: () => {
        void this.router.navigateByUrl('/auth/login');
      },
    });
  }
}

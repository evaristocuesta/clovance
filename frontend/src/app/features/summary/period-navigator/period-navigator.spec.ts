import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PeriodNavigator } from './period-navigator';
import { SummaryPeriod } from '../models/summary-period.model';

describe('PeriodNavigator', () => {
  let fixture: ComponentFixture<PeriodNavigator>;
  let latestPeriod: SummaryPeriod | undefined;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PeriodNavigator],
    }).compileComponents();

    fixture = TestBed.createComponent(PeriodNavigator);
    fixture.componentRef.setInput('accounts', [
      {
        id: 'asset-account',
        name: 'Asset account',
        type: 'Checking',
        currency: 'EUR',
        balance: 0,
        version: 0,
      },
      {
        id: 'liability-account',
        name: 'Loan',
        type: 'Loan',
        currency: 'EUR',
        balance: 0,
        version: 0,
      },
    ]);
    fixture.componentRef.setInput('currencyOptions', [{ code: 'EUR', name: 'Euro', symbol: '€' }]);
    fixture.componentInstance.periodChange.subscribe((period) => (latestPeriod = period));
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('clears a selected account when it is no longer available', async () => {
    const accountTrigger = fixture.nativeElement.querySelector(
      '#summary-account',
    ) as HTMLButtonElement;
    accountTrigger.click();
    fixture.detectChanges();
    await fixture.whenStable();

    const options = Array.from(
      document.querySelectorAll('#summary-account-listbox [role="option"]'),
    ) as HTMLElement[];
    const assetOption = options.find((option) => option.textContent?.trim() === 'Asset account');
    assetOption?.click();
    fixture.detectChanges();
    await fixture.whenStable();

    expect(latestPeriod?.accountId).toBe('asset-account');

    fixture.componentRef.setInput('accounts', [
      {
        id: 'liability-account',
        name: 'Loan',
        type: 'Loan',
        currency: 'EUR',
        balance: 0,
        version: 0,
      },
    ]);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(latestPeriod?.accountId).toBeNull();
    fixture.destroy();
  });
});

import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Account } from '../models/account.model';
import { AccountCard } from './account-card';

const baseAccount: Account = {
  id: 'acc-1',
  name: 'Main account',
  type: 'Checking',
  currency: 'EUR',
  balance: 1250.5,
  version: 0,
};

describe('AccountCard', () => {
  let component: AccountCard;
  let fixture: ComponentFixture<AccountCard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AccountCard],
    }).compileComponents();

    fixture = TestBed.createComponent(AccountCard);
    fixture.componentRef.setInput('account', baseAccount);
    fixture.componentRef.setInput('currencySymbolMap', { EUR: '€' });
    fixture.detectChanges();
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('shows the balance, type label and a link to the account transactions', () => {
    const text = fixture.nativeElement.textContent as string;
    const link = fixture.nativeElement.querySelector('a') as HTMLAnchorElement | null;

    expect(text).toContain('Balance');
    expect(text).toContain('€1,250.50');
    expect(text).toContain('Checking');
    expect(link).not.toBeNull();
    expect(link?.getAttribute('href')).toBe('/transactions?accountId=acc-1');
  });

  it('shows a negative balance for a liability account', async () => {
    fixture.componentRef.setInput('account', {
      ...baseAccount,
      type: 'Mortgage',
      name: 'Home Mortgage',
      balance: -159760,
    });
    fixture.detectChanges();
    await fixture.whenStable();

    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Mortgage');
    expect(text).toContain('-€159,760.00');
  });

  it('hides the balance for an archived account', async () => {
    fixture.componentRef.setInput('account', { ...baseAccount, balance: 0, isDeleted: true });
    fixture.detectChanges();
    await fixture.whenStable();

    const text = fixture.nativeElement.textContent as string;

    expect(text).not.toContain('Balance');
    expect(text).toContain('Deleted');
    expect(fixture.nativeElement.querySelector('a')).toBeNull();
  });
});

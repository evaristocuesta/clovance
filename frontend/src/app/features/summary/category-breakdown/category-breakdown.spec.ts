import { ComponentFixture, TestBed } from '@angular/core/testing';

import { CategoryBreakdown } from './category-breakdown';
import { EChart } from '@shared/ui/echart/echart';
import { CategoryBreakdownSlice } from '../models/summary.model';

const slices: CategoryBreakdownSlice[] = [
  { categoryId: 'everyday', name: 'Everyday', color: '#22C55E', amount: 65, percentage: 65 },
  { categoryId: 'home', name: 'Home', color: null, amount: 35, percentage: 35 },
  { categoryId: null, name: null, color: null, amount: 10, percentage: 9.09 },
];

describe('CategoryBreakdown', () => {
  let fixture: ComponentFixture<CategoryBreakdown>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [CategoryBreakdown] })
      // The chart needs ResizeObserver and a canvas, unavailable in the test environment.
      .overrideComponent(EChart, { set: { template: '', imports: [] } })
      .compileComponents();

    fixture = TestBed.createComponent(CategoryBreakdown);
    fixture.componentRef.setInput('slices', slices);
    fixture.componentRef.setInput('total', 110);
    fixture.componentRef.setInput('currency', 'EUR');
    fixture.componentRef.setInput('currencyOptions', [{ code: 'EUR', symbol: '€' }]);
    await fixture.whenStable();
  });

  it('renders one row per slice and translates the uncategorized slice', () => {
    const rows = fixture.nativeElement.querySelectorAll('li');
    const text = fixture.nativeElement.textContent as string;

    expect(rows.length).toBe(3);
    expect(text).toContain('Everyday');
    expect(text).toContain('Uncategorized');
  });

  it('falls back to the neutral gray dot when a slice has no color', () => {
    const dots = Array.from(
      fixture.nativeElement.querySelectorAll('li span:first-child'),
    ) as HTMLElement[];

    expect(dots[0].style.backgroundColor).toBe('rgb(34, 197, 94)');
    expect(dots[1].style.backgroundColor).toBe('rgb(148, 163, 184)');
  });

  it('emits the selected type when toggling', async () => {
    const emitted: Array<'Income' | 'Expense'> = [];
    fixture.componentInstance.typeChange.subscribe((value) => emitted.push(value));

    const buttons = Array.from(
      fixture.nativeElement.querySelectorAll('button'),
    ) as HTMLButtonElement[];
    buttons.find((button) => button.textContent?.includes('Income'))?.click();
    await fixture.whenStable();

    expect(emitted).toEqual(['Income']);
  });

  it('shows the empty state when there are no slices', async () => {
    fixture.componentRef.setInput('slices', []);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelectorAll('li').length).toBe(0);
    expect(fixture.nativeElement.textContent).toContain('No transactions in this month');
  });
});

import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { Currency } from '@features/accounts/models/currency.model';
import { EChart, EChartsOption } from '@shared/ui/echart/echart';
import { formatCurrency } from '@shared/utils/currency-utils';
import { CategoryBreakdownSlice } from '../models/summary.model';

@Component({
  selector: 'app-category-breakdown',
  imports: [EChart, TranslocoDirective],
  templateUrl: './category-breakdown.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './category-breakdown.css',
})
export class CategoryBreakdown {
  private static readonly NEUTRAL_COLOR = '#94A3B8';

  private readonly translocoService = inject(TranslocoService);

  readonly title = input('');
  readonly slices = input<CategoryBreakdownSlice[]>([]);
  readonly total = input(0);
  readonly currency = input('EUR');
  readonly currencyOptions = input<Currency[]>([]);
  readonly language = input('en');
  readonly type = input<'Income' | 'Expense'>('Expense');
  readonly typeChange = output<'Income' | 'Expense'>();

  protected readonly uncategorizedLabel = computed(() =>
    this.translocoService.translate('transactions.uncategorized', {}, this.language()),
  );

  protected readonly options = computed<EChartsOption>(() => {
    const slices = this.slices();

    return {
      tooltip: {
        trigger: 'item',
        valueFormatter: (value) =>
          formatCurrency(Number(value), this.currency(), this.currencyOptions(), this.language()),
      },
      series: [
        {
          type: 'pie',
          radius: ['45%', '70%'],
          avoidLabelOverlap: true,
          label: { show: false },
          labelLine: { show: false },
          data: slices.map((slice) => ({
            name: slice.name ?? this.uncategorizedLabel(),
            value: slice.amount,
            itemStyle: { color: slice.color ?? CategoryBreakdown.NEUTRAL_COLOR },
          })),
        },
      ],
    };
  });

  protected selectType(type: 'Income' | 'Expense'): void {
    if (type !== this.type()) {
      this.typeChange.emit(type);
    }
  }

  protected formatAmount(amount: number): string {
    return formatCurrency(amount, this.currency(), this.currencyOptions(), this.language());
  }

  protected formatPercentage(percentage: number): string {
    const locale = this.language().toLowerCase().startsWith('es') ? 'es-ES' : 'en-US';
    return new Intl.NumberFormat(locale, {
      style: 'percent',
      minimumFractionDigits: 1,
      maximumFractionDigits: 1,
    }).format(percentage / 100);
  }

  protected colorOf(slice: CategoryBreakdownSlice): string {
    return slice.color ?? CategoryBreakdown.NEUTRAL_COLOR;
  }
}

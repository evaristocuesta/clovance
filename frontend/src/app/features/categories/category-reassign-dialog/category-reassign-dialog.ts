import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { TranslocoDirective } from '@jsverse/transloco';
import { Dialog } from '@shared/ui/dialog/dialog';
import { Icon } from '@shared/ui/icon/icon';
import { SearchableSelect } from '@shared/ui/searchable-select/searchable-select';
import type { SearchableSelectOption } from '@shared/ui/searchable-select/searchable-select';
import { Category } from '../models/category.model';

export interface CategoryReassignDialogData {
  category: Category;
  categories: Category[];
}

@Component({
  selector: 'app-category-reassign-dialog',
  imports: [TranslocoDirective, Dialog, Icon, SearchableSelect],
  templateUrl: './category-reassign-dialog.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CategoryReassignDialog {
  dialogRef = inject<DialogRef<string>>(DialogRef);
  data = inject<CategoryReassignDialogData>(DIALOG_DATA);

  readonly selected = signal('');

  readonly targets = computed(() =>
    this.data.categories
      .filter(
        (candidate) =>
          candidate.id !== this.data.category.id &&
          candidate.type === this.data.category.type &&
          !candidate.isArchived,
      )
      .sort(
        (left, right) => left.sortOrder - right.sortOrder || left.name.localeCompare(right.name),
      ),
  );

  readonly targetOptions = computed<SearchableSelectOption[]>(() =>
    this.targets().map((target) => ({
      value: target.id,
      label: target.name,
      depth: target.parentId ? 1 : 0,
    })),
  );

  protected onChange(value: string): void {
    this.selected.set(value);
  }

  protected confirm(): void {
    if (this.selected()) {
      this.dialogRef.close(this.selected());
    }
  }

  protected cancel(): void {
    this.dialogRef.close();
  }
}

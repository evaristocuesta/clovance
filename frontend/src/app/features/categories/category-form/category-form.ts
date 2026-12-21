import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { FormField, FormRoot, form, maxLength, required } from '@angular/forms/signals';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { Dialog } from '@shared/ui/dialog/dialog';
import { Icon } from '@shared/ui/icon/icon';
import { ToastService } from '@shared/ui/toast/toast.service';
import { SearchableSelect } from '@shared/ui/searchable-select/searchable-select';
import type { SearchableSelectOption } from '@shared/ui/searchable-select/searchable-select';
import { Category, CategoryType } from '../models/category.model';
import { CategoryService } from '../services/category.service';

export interface CategoryFormData {
  type: CategoryType;
  category?: Category;
  categories: Category[];
}

interface CategoryFormValue {
  name: string;
  type: CategoryType;
  parentId: string;
  color: string;
}

@Component({
  selector: 'app-category-form',
  imports: [TranslocoDirective, FormField, FormRoot, Icon, Dialog, SearchableSelect],
  templateUrl: './category-form.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CategoryForm implements OnInit {
  readonly errorMessage = signal('');

  readonly category = signal<CategoryFormValue>({
    name: '',
    type: 'Expense',
    parentId: '',
    color: '',
  });

  private readonly categoryService = inject(CategoryService);
  private readonly toastService = inject(ToastService);
  private readonly translocoService = inject(TranslocoService);

  dialogRef = inject<DialogRef>(DialogRef);
  data = inject<CategoryFormData | undefined>(DIALOG_DATA);

  readonly palette = Category.PALETTE;
  readonly typeOptions: readonly SearchableSelectOption[] = [
    { value: 'Expense', labelKey: 'categories.sections.expense' },
    { value: 'Income', labelKey: 'categories.sections.income' },
  ];
  readonly isEditing = computed(() => !!this.data?.category);
  readonly titleKey = computed(() =>
    this.isEditing() ? 'categories.form.editTitle' : 'categories.form.createTitle',
  );

  readonly parentOptions = computed(() => {
    const type = this.category().type;
    const selfId = this.data?.category?.id;

    return (this.data?.categories ?? [])
      .filter(
        (candidate) =>
          candidate.type === type &&
          candidate.parentId === null &&
          !candidate.isArchived &&
          candidate.id !== selfId,
      )
      .sort(
        (left, right) => left.sortOrder - right.sortOrder || left.name.localeCompare(right.name),
      );
  });

  readonly parentSelectOptions = computed<SearchableSelectOption[]>(() =>
    this.parentOptions().map((parent) => ({ value: parent.id, label: parent.name })),
  );

  readonly categoryForm = form(
    this.category,
    (schemaPath) => {
      required(schemaPath.name, { message: 'categories.name.required' });
      maxLength(schemaPath.name, 100, { message: 'categories.name.max_length' });
      required(schemaPath.type, { message: 'categories.type.invalid' });
    },
    {
      submission: {
        action: async (field) => {
          this.errorMessage.set('');

          try {
            const formValue = field().value();
            const parentId = formValue.parentId || null;
            const color = formValue.color || null;

            if (this.data?.category) {
              await firstValueFrom(
                this.categoryService.updateCategory(this.data.category.id, {
                  name: formValue.name.trim(),
                  parentId,
                  color,
                  version: this.data.category.version,
                }),
              );
            } else {
              await firstValueFrom(
                this.categoryService.createCategory({
                  name: formValue.name.trim(),
                  type: formValue.type,
                  parentId,
                  color,
                }),
              );
            }

            this.toastService.success(this.translocoService.translate('categories.saved'));
            this.dialogRef.close(true);
          } catch (err: unknown) {
            const errorCode = (err as { error?: { errorCode?: string } })?.error?.errorCode;
            this.errorMessage.set(errorCode ?? 'categories.serverError');
          }
        },
      },
    },
  );

  ngOnInit(): void {
    const category = this.data?.category;

    if (!category) {
      this.category.update((value) => ({ ...value, type: this.data?.type ?? 'Expense' }));
      return;
    }

    this.category.set({
      name: category.name,
      type: category.type,
      parentId: category.parentId ?? '',
      color: category.color ?? '',
    });
  }

  protected selectColor(color: string): void {
    this.category.update((value) => ({ ...value, color }));
  }
}

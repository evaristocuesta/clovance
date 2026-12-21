import { ChangeDetectionStrategy, Component, computed, input, model, output } from '@angular/core';
import { FormValueControl } from '@angular/forms/signals';
import { SearchableSelect } from '@shared/ui/searchable-select/searchable-select';
import { Category } from '../models/category.model';

interface CategoryGroup {
  root: Category;
  children: Category[];
}

@Component({
  selector: 'app-category-picker',
  imports: [SearchableSelect],
  templateUrl: './category-picker.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CategoryPicker implements FormValueControl<string> {
  /** Bound to the form field with `[formField]`; the only required part of the contract. */
  readonly value = model.required<string>();
  /** Restricts the options to the categories of a transaction type. */
  readonly type = input<string | null>(null);
  readonly categories = input<Category[]>([]);
  readonly controlId = input('category');
  readonly placeholderKey = input('transactions.uncategorized');
  readonly disabled = input(false);

  readonly invalid = input(false);
  readonly touched = input(false);
  readonly touch = output<void>();
  /** Emits only user changes, not programmatic writes such as a history suggestion. */
  readonly selectionChange = output<string>();

  readonly groups = computed<CategoryGroup[]>(() => {
    const type = this.type();
    const available = this.categories().filter(
      (category) => !category.isArchived && (type === null || category.type === type),
    );

    const roots = available
      .filter((category) => category.parentId === null)
      .sort(compareCategories);

    return roots.map((root) => ({
      root,
      children: available
        .filter((category) => category.parentId === root.id)
        .sort(compareCategories),
    }));
  });

  readonly selectGroups = computed(() =>
    this.groups().map((group) => ({
      label: group.root.name,
      hideLabel: true,
      options: [
        {
          value: group.root.id,
          label: group.root.name,
          depth: 0,
          uppercase: true,
        },
        ...group.children.map((child) => ({
          value: child.id,
          label: child.name,
          depth: 1,
          uppercase: false,
        })),
      ],
    })),
  );

  protected onValueChange(value: string): void {
    this.value.set(value);
  }

  protected onSelectionChange(value: string): void {
    this.selectionChange.emit(value);
  }

  protected onTouch(): void {
    this.touch.emit();
  }
}

function compareCategories(left: Category, right: Category): number {
  return left.sortOrder - right.sortOrder || left.name.localeCompare(right.name);
}

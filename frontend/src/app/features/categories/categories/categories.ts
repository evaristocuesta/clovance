import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { TranslocoDirective, TranslocoService } from '@jsverse/transloco';
import { DialogService } from '@shared/ui/dialog/dialog.service';
import { ConfirmDialog } from '@shared/ui/confirm-dialog/confirm-dialog';
import { Icon } from '@shared/ui/icon/icon';
import { ToastService } from '@shared/ui/toast/toast.service';
import { Category, CategoryType } from '../models/category.model';
import { CategoryService } from '../services/category.service';
import { CategoryForm, CategoryFormData } from '../category-form/category-form';
import {
  CategoryReassignDialog,
  CategoryReassignDialogData,
} from '../category-reassign-dialog/category-reassign-dialog';

interface CategoryNode {
  root: Category;
  children: Category[];
}

interface CategorySection {
  type: CategoryType;
  groups: CategoryNode[];
}

@Component({
  selector: 'app-categories',
  imports: [TranslocoDirective, Icon],
  templateUrl: './categories.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Categories implements OnInit {
  private readonly categoryService = inject(CategoryService);
  private readonly dialogService = inject(DialogService);
  private readonly translocoService = inject(TranslocoService);
  private readonly toastService = inject(ToastService);

  readonly categories = signal<Category[]>([]);
  readonly includeArchived = signal(false);
  readonly loading = signal(true);
  readonly errorMessage = signal('');

  readonly sections = computed<CategorySection[]>(() =>
    (['Expense', 'Income'] as const).map((type) => {
      const list = this.categories().filter((category) => category.type === type);

      return {
        type,
        groups: list
          .filter((category) => category.parentId === null)
          .sort(compareCategories)
          .map((root) => ({
            root,
            children: list
              .filter((category) => category.parentId === root.id)
              .sort(compareCategories),
          })),
      };
    }),
  );

  ngOnInit(): void {
    this.load();
  }

  protected toggleArchived(event: Event): void {
    this.includeArchived.set((event.target as HTMLInputElement).checked);
    this.load();
  }

  protected onCreate(type: CategoryType): void {
    const ref = this.dialogService.open<boolean>(CategoryForm, {
      height: 'auto',
      data: { type, categories: this.categories() } satisfies CategoryFormData,
    });

    ref.closed.subscribe((created) => {
      if (created) {
        this.load();
      }
    });
  }

  protected onEdit(category: Category): void {
    const ref = this.dialogService.open<boolean>(CategoryForm, {
      height: 'auto',
      data: {
        type: category.type,
        category,
        categories: this.categories(),
      } satisfies CategoryFormData,
    });

    ref.closed.subscribe((updated) => {
      if (updated) {
        this.load();
      }
    });
  }

  protected onArchive(category: Category): void {
    const ref = this.dialogService.open(ConfirmDialog, {
      height: 'auto',
      data: {
        title: this.translocoService.translate('categories.confirmArchive.title'),
        message: this.translocoService.translate('categories.confirmArchive.message', {
          name: category.name,
        }),
        confirmText: this.translocoService.translate('categories.actions.archive'),
        confirmIcon: 'trash-bin',
        cancelText: this.translocoService.translate('categories.actions.cancel'),
        danger: true,
      },
    });

    ref.closed.subscribe((confirmed) => {
      if (confirmed) {
        this.archive(category);
      }
    });
  }

  protected onRestore(category: Category): void {
    this.categoryService.restoreCategory(category.id).subscribe({
      next: () => {
        this.toastService.success(this.translocoService.translate('categories.restored'));
        this.load();
      },
      error: (err: unknown) => this.showError(err),
    });
  }

  protected moveRoot(type: CategoryType, index: number, direction: -1 | 1): void {
    const section = this.sections().find((candidate) => candidate.type === type);

    if (!section) {
      return;
    }

    this.reorder(
      section.groups.map((group) => group.root),
      index,
      direction,
    );
  }

  protected moveChild(children: Category[], index: number, direction: -1 | 1): void {
    this.reorder(children, index, direction);
  }

  private archive(category: Category, reassignTo?: string): void {
    this.categoryService.archiveCategory(category.id, reassignTo).subscribe({
      next: () => {
        this.toastService.success(this.translocoService.translate('categories.archivedMessage'));
        this.load();
      },
      error: (err: unknown) => {
        if ((err as { error?: { errorCode?: string } })?.error?.errorCode === 'categories.in_use') {
          this.openReassignDialog(category);
          return;
        }

        this.showError(err);
      },
    });
  }

  private openReassignDialog(category: Category): void {
    const ref = this.dialogService.open<string>(CategoryReassignDialog, {
      height: 'auto',
      data: {
        category,
        categories: this.categories(),
      } satisfies CategoryReassignDialogData,
    });

    ref.closed.subscribe((targetId) => {
      if (targetId) {
        this.archive(category, targetId);
      }
    });
  }

  private reorder(siblings: Category[], index: number, direction: -1 | 1): void {
    const target = index + direction;

    if (target < 0 || target >= siblings.length) {
      return;
    }

    const reordered = [...siblings];
    [reordered[index], reordered[target]] = [reordered[target], reordered[index]];

    this.categoryService
      .reorderCategories(
        reordered.map((category, position) => ({ id: category.id, sortOrder: position })),
      )
      .subscribe({
        next: () => this.load(),
        error: (err: unknown) => this.showError(err),
      });
  }

  private load(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.categoryService.getCategories(this.includeArchived()).subscribe({
      next: (categories) => {
        this.categories.set(categories);
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.showError(err);
        this.categories.set([]);
        this.loading.set(false);
      },
    });
  }

  private showError(err: unknown): void {
    const errorCode = (err as { error?: { errorCode?: string } })?.error?.errorCode;
    this.errorMessage.set(errorCode ?? 'categories.serverError');
  }
}

function compareCategories(left: Category, right: Category): number {
  return left.sortOrder - right.sortOrder || left.name.localeCompare(right.name);
}

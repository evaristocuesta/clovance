export type CategoryType = 'Income' | 'Expense';

export interface Category {
  id: string;
  name: string;
  type: CategoryType;
  parentId: string | null;
  parentName: string | null;
  color: string | null;
  sortOrder: number;
  isArchived: boolean;
  usageCount: number;
  /** Optimistic concurrency token. Sent back on update so a stale edit is refused. */
  version: number;
}

export interface SaveCategory {
  name: string;
  /** Only sent when creating; the type is immutable afterwards. */
  type?: CategoryType;
  parentId: string | null;
  color: string | null;
  version?: number;
}

export interface CategoryOrderItem {
  id: string;
  sortOrder: number;
}

export namespace Category {
  /** Colors offered in the form. The API stores the chosen #RRGGBB value. */
  export const PALETTE = [
    '#22C55E',
    '#14B8A6',
    '#3B82F6',
    '#6366F1',
    '#8B5CF6',
    '#EC4899',
    '#EF4444',
    '#F59E0B',
    '#EAB308',
    '#84CC16',
    '#64748B',
    '#94A3B8',
  ];

  export function isRoot(category: Category): boolean {
    return category.parentId === null;
  }
}

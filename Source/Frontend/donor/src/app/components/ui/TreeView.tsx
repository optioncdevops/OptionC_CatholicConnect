import { useState } from 'react'
import { ChevronRight, ChevronsDownUp, ChevronsUpDown } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
import { Avatar } from './Avatar'
import { Button } from './Button'

/** One person (or item) of a `TreeView`, with the items below it. */
export interface TreeViewItem {
  /** Stable id of the item; also the end of the element ids (`{id}Node{itemId}`). */
  id: string
  /** The name on the card (its initials draw the avatar). */
  title: string
  /** A short line under the name (`2 Invited · Team $40.00`). */
  subtitle?: string
  /** The figure at the end of the card (an amount). */
  value?: string
  /** `success` draws the figure as a green pill (someone who gave); `muted` as a quiet one. */
  valueTone?: 'success' | 'muted'
  children: readonly TreeViewItem[]
}

export interface TreeViewProps {
  /** Id of the tree (`treeGiving`); every card takes it as a prefix. */
  id: string
  items: readonly TreeViewItem[]
  /** Label of the tree for a screen reader. */
  label: string
  /** The open / closed branches, from `useTreeView` (shared with `TreeViewActions`, which may sit in the card header). */
  state: TreeViewState
}

/** Which branches of a tree are closed, and the actions on them (`useTreeView`). */
export interface TreeViewState {
  closed: ReadonlySet<string>
  toggle: (itemId: string) => void
  expandAll: () => void
  collapseAll: () => void
  /** The tree has at least one branch that can close. */
  canToggle: boolean
  allOpen: boolean
  allClosed: boolean
}

/** The ids of every item that has children (the ones a toggle can close). */
const parentIds = (items: readonly TreeViewItem[]): string[] => items.flatMap((item) => (item.children.length > 0 ? [item.id, ...parentIds(item.children)] : []))

function TreeViewNode({ treeId, item, closed, onToggle, nested = false }: { treeId: string; item: TreeViewItem; closed: ReadonlySet<string>; onToggle: (itemId: string) => void; nested?: boolean }) {
  const hasChildren = item.children.length > 0
  const open = hasChildren && !closed.has(item.id)
  return (
    <li role="treeitem" aria-expanded={hasChildren ? open : undefined} aria-label={item.title} className={cn('relative', nested && 'before:absolute before:top-6 before:-left-6 before:w-6 before:border-t before:border-line-strong')}>
      <div id={`${treeId}Node${item.id}`} className="flex min-w-0 items-center gap-3 rounded-xl border border-line bg-surface px-3 py-2 shadow-card transition-colors hover:border-primary-300 dark:hover:border-primary-700">
        {hasChildren ? (
          <button
            id={`${treeId}Toggle${item.id}`}
            type="button"
            aria-label={open ? `Collapse ${item.title}` : `Expand ${item.title}`}
            onClick={() => { onToggle(item.id) }}
            className="flex size-6 shrink-0 items-center justify-center rounded-md text-fg-muted hover:bg-surface-muted hover:text-fg"
          >
            <ChevronRight className={cn('size-4 transition-transform', open && 'rotate-90')} aria-hidden />
          </button>
        ) : <span className="size-6 shrink-0" aria-hidden />}
        <Avatar name={item.title} size="sm" />
        <div className="min-w-0 flex-1">
          <p className="truncate text-sm font-semibold text-fg">{item.title}</p>
          {item.subtitle && <p className="truncate text-xs text-fg-muted">{item.subtitle}</p>}
        </div>
        {item.value !== undefined && (
          <span className={cn('shrink-0 rounded-full px-2.5 py-0.5 text-sm font-semibold tabular-nums', item.valueTone === 'success' ? 'bg-success-50 text-success-700 dark:bg-success-700/20 dark:text-success-400' : 'bg-surface-muted text-fg-muted')}>{item.value}</span>
        )}
      </div>
      {open && (
        // The children hang from a vertical line under the parent; each one is joined to it by a short horizontal line.
        <ul role="group" className="mt-2 ml-6 flex flex-col gap-2 border-l border-line-strong pl-6">
          {item.children.map((child) => <TreeViewNode key={child.id} treeId={treeId} item={child} closed={closed} onToggle={onToggle} nested />)}
        </ul>
      )}
    </li>
  )
}

/** The open / closed state of a `TreeView`: everything open at first; Expand All and Collapse All work on the whole tree. */
export function useTreeView(items: readonly TreeViewItem[]): TreeViewState {
  const [closed, setClosed] = useState<ReadonlySet<string>>(() => new Set())
  const parents = parentIds(items)
  return {
    closed,
    toggle: (itemId) => {
      setClosed((current) => {
        const next = new Set(current)
        if (next.has(itemId)) next.delete(itemId)
        else next.add(itemId)
        return next
      })
    },
    expandAll: () => { setClosed(new Set()) },
    collapseAll: () => { setClosed(new Set(parents)) },
    canToggle: parents.length > 0,
    allOpen: closed.size === 0,
    allClosed: parents.length > 0 && parents.every((itemId) => closed.has(itemId)),
  }
}

/** Expand All / Collapse All of a `TreeView` (ids `{id}ExpandAll`, `{id}CollapseAll`); nothing when no branch can close. Put it in the card header beside the title. */
export function TreeViewActions({ id, state }: { id: string; state: TreeViewState }) {
  if (!state.canToggle) return null
  return (
    <div className="flex items-center gap-2">
      <Button id={`${id}ExpandAll`} variant="outline" size="sm" startIcon={<ChevronsUpDown className="size-4" />} disabled={state.allOpen} onClick={state.expandAll}>Expand All</Button>
      <Button id={`${id}CollapseAll`} variant="outline" size="sm" startIcon={<ChevronsDownUp className="size-4" />} disabled={state.allClosed} onClick={state.collapseAll}>Collapse All</Button>
    </div>
  )
}

/**
 * A hierarchy of people as cards joined by connector lines (Donor, 2026-11-25: the Giving / Invited Tree): an avatar, the name, a short line
 * under it and a figure at the end; each branch opens and closes. The state comes from `useTreeView`, so `TreeViewActions` can sit elsewhere.
 */
export function TreeView({ id, items, label, state }: TreeViewProps) {
  return (
    <ul id={id} role="tree" aria-label={label} className="flex flex-col gap-2 overflow-x-auto pb-1">
      {items.map((item) => <TreeViewNode key={item.id} treeId={id} item={item} closed={state.closed} onToggle={state.toggle} />)}
    </ul>
  )
}

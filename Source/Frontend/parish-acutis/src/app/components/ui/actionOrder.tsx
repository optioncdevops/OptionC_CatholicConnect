import { Children, Fragment, isValidElement, type ReactNode } from 'react'

/** The children with fragments opened, in order. */
function flatten(nodes: ReactNode): ReactNode[] {
  return Children.toArray(nodes).flatMap((node) => (isValidElement(node) && node.type === Fragment ? flatten((node.props as { children?: ReactNode }).children) : [node]))
}

/** Whether a node is the Cancel button of a row (id `btnCancel...`), directly or inside a wrapper such as `Show`. */
function isCancel(node: ReactNode): boolean {
  if (!isValidElement(node)) return false
  const props = node.props as { id?: unknown; children?: ReactNode }
  if (typeof props.id === 'string') return props.id.startsWith('btnCancel')
  return Children.toArray(props.children).some(isCancel)
}

/**
 * The buttons of a page bar or a dialog footer in the owner's order of 2026-12-07: Cancel first, then Save (or the other actions) in the order the page
 * writes them. This replaces the Save-first order of rule F-21 (2026-11-16, confirmed 2026-11-26) in this app. The Cancel button is found by its id
 * (`btnCancel{Feature}`, the naming rule of every dismiss button); the order is the DOM order too, so the Tab order follows what the eye sees.
 */
export function inActionOrder(children: ReactNode): ReactNode[] {
  const items = flatten(children)
  return [...items.filter(isCancel), ...items.filter((node) => !isCancel(node))]
}

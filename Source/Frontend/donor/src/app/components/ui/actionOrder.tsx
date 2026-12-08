import { Children, Fragment, isValidElement, type ReactNode } from 'react'

/** The children with fragments opened, in order. */
function flatten(nodes: ReactNode): ReactNode[] {
  return Children.toArray(nodes).flatMap((node) => (isValidElement(node) && node.type === Fragment ? flatten((node.props as { children?: ReactNode }).children) : [node]))
}

/** Whether a node is the Cancel control of a row (its id contains `cancel`, or its caption is Cancel), directly or inside a wrapper such as `Show`. */
function isCancel(node: ReactNode): boolean {
  if (!isValidElement<{ id?: string; children?: ReactNode }>(node)) return false
  if (node.props.id?.toLowerCase().includes('cancel') || node.props.children === 'Cancel') return true
  return Children.toArray(node.props.children).some(isCancel)
}

/**
 * The buttons of a page bar, a dialog footer or an inline row in the owner's order of 2026-12-07: Cancel first, then Save (or the other actions) in the
 * order the caller writes them. The DOM order follows, so the Tab order matches what is seen.
 */
export function inActionOrder(children: ReactNode): ReactNode[] {
  const items = flatten(children)
  const cancelIndex = items.findIndex(isCancel)
  return cancelIndex > 0 ? [items[cancelIndex], ...items.slice(0, cancelIndex), ...items.slice(cancelIndex + 1)] : items
}

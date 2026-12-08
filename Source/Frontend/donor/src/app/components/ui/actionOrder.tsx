import { Children, Fragment, isValidElement, type ReactNode } from 'react'

/** The children with fragments opened, in order. */
function flatten(nodes: ReactNode): ReactNode[] {
  return Children.toArray(nodes).flatMap((node) => (isValidElement(node) && node.type === Fragment ? flatten((node.props as { children?: ReactNode }).children) : [node]))
}

/**
 * Whether a node is the Cancel control of a row (its id contains `cancel`, or its caption is Cancel), directly or inside a wrapper such as `Show`. A control whose
 * caption is another text ("Cancel Order", an action of its own) is not the dismiss control and keeps its place.
 */
function isCancel(node: ReactNode): boolean {
  if (!isValidElement<{ id?: string; children?: ReactNode }>(node)) return false
  const caption = node.props.children
  if (node.props.id?.toLowerCase().includes('cancel') && (typeof caption !== 'string' || caption === 'Cancel')) return true
  if (caption === 'Cancel') return true
  return Children.toArray(node.props.children).some(isCancel)
}

/**
 * The buttons of a page bar, a dialog footer or an inline row in the owner's order of 2026-12-08, the same in every app: Save (or the other actions) first, in the
 * order the caller writes them, and Cancel last (it replaces the Cancel-first order of 2026-12-07). The DOM order follows, so the Tab order matches what is seen.
 */
export function inActionOrder(children: ReactNode): ReactNode[] {
  const items = flatten(children)
  const cancelIndex = items.findIndex(isCancel)
  return cancelIndex >= 0 && cancelIndex < items.length - 1 ? [...items.slice(0, cancelIndex), ...items.slice(cancelIndex + 1), items[cancelIndex]] : items
}

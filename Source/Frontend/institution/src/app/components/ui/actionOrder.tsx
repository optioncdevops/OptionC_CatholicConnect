import { Children, Fragment, isValidElement, type ReactNode } from 'react'

/** The children with fragments opened, in order. */
function flatten(nodes: ReactNode): ReactNode[] {
  return Children.toArray(nodes).flatMap((node) => (isValidElement(node) && node.type === Fragment ? flatten((node.props as { children?: ReactNode }).children) : [node]))
}

/**
 * Whether a node is the Cancel button of a row (id `btnCancel...`), directly or inside a wrapper such as `Show`. A button whose caption is another text
 * ("Cancel Order", an action of its own) is not the dismiss button and keeps its place.
 */
function isCancel(node: ReactNode): boolean {
  if (!isValidElement(node)) return false
  const props = node.props as { id?: unknown; children?: ReactNode }
  if (typeof props.id === 'string') return props.id.startsWith('btnCancel') && (typeof props.children !== 'string' || props.children === 'Cancel')
  return Children.toArray(props.children).some(isCancel)
}

/**
 * The buttons of a page bar or a dialog footer in the owner's order of 2026-12-08, the same in every app: Save (or the other actions) first, in the order the page
 * writes them, and Cancel last (rule F-21; it replaces the Cancel-first order of 2026-12-07). The Cancel button is found by its id (`btnCancel{Feature}`, the naming
 * rule of every dismiss button); the order is the DOM order too, so the Tab order follows what the eye sees.
 */
export function inActionOrder(children: ReactNode): ReactNode[] {
  const items = flatten(children)
  return [...items.filter((node) => !isCancel(node)), ...items.filter(isCancel)]
}

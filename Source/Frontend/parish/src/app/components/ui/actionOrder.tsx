import { Children, Fragment, isValidElement, type ReactNode } from 'react'

/** The children with fragments opened, in order. */
function flatten(nodes: ReactNode): ReactNode[] {
  return Children.toArray(nodes).flatMap((node) => (isValidElement(node) && node.type === Fragment ? flatten((node.props as { children?: ReactNode }).children) : [node]))
}

/**
 * The buttons of a bar or a dialog footer in the order the owner set (rule F-21, owner instruction 2026-11-16, confirmed 2026-11-26): the primary action (Save, Confirm,
 * Approve) first and Cancel last. Pages write them in that order and it is kept as written, in the DOM too, so the Tab order follows what the eye sees. (From 2026-11-25 to
 * 2026-11-26 this reversed the buttons to put Cancel first; the owner asked for Save first again.)
 */
export function inActionOrder(children: ReactNode): ReactNode[] {
  return flatten(children)
}

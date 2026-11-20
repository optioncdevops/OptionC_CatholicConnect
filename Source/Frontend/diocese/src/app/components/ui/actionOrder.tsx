import { Children, Fragment, isValidElement, type ReactNode } from 'react'

/** The children with fragments opened, in order. */
function flatten(nodes: ReactNode): ReactNode[] {
  return Children.toArray(nodes).flatMap((node) => (isValidElement(node) && node.type === Fragment ? flatten((node.props as { children?: ReactNode }).children) : [node]))
}

/**
 * The buttons of a bar or a dialog footer in the order people expect (the web convention of the USA): the secondary action (Cancel, Close) first, the primary action
 * (Save, Confirm) last, the group at the right. A page writes the primary first and the Cancel last; this puts them in the display order, in the DOM too, so the Tab order
 * follows what the eye sees.
 */
export function inActionOrder(children: ReactNode): ReactNode[] {
  return flatten(children).reverse()
}

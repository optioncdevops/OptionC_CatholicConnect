/** Whether this page is shown inside a frame of another page (the payment window of the portal shows its return page in one). */
export const isInFrame = (): boolean => window.parent !== window

/** Sends a message to the page that holds this frame, addressed to this origin only; nothing happens when the page is not in a frame. */
export const postToParent = (message: unknown): void => {
  if (isInFrame()) window.parent.postMessage(message, window.location.origin)
}

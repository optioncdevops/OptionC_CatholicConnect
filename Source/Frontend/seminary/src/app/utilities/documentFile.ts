import { env } from '@app/config/env'

/** A signed link to a stored file as the API answers it (`FileLinkResult`): the path under the API's `Doc_BasePath`, with forward slashes, and a token that expires after a few minutes. */
export interface DocumentFileLink {
  relativePath: string
  token: string
}

/** What the document page needs from the tab that opened it: the link and the file's name for the tab title. */
export interface DocumentViewState extends DocumentFileLink {
  fileName: string
}

/** The app route that shows one document (the relative path follows it): the address bar shows this path, never the token. */
export const DOCUMENT_VIEW_ROUTE = '/document'

/** The path of the Seminary API's file links under `VITE_DOC_BASE_URL`: the gateway prefix of the API (`/seminary`) and its `/files` endpoint. */
const DOCUMENT_FILES_PATH = 'seminary/files'

/** The start of the `localStorage` key that hands a link to the document page (the OptionC eForms print pattern): the page reads it once and removes it. */
const STATE_KEY_PREFIX = 'seminary.document:'

/** The relative path with forward slashes, each part escaped for a URL. */
const escapedPath = (relativePath: string): string => relativePath.split('/').filter((part) => part !== '').map(encodeURIComponent).join('/')

/** The `localStorage` key of one document's link. */
const stateKey = (relativePath: string): string => `${STATE_KEY_PREFIX}${relativePath.split('/').filter((part) => part !== '').join('/')}`

/** The URL that fetches a linked file: `VITE_DOC_BASE_URL` + `seminary/files` + the relative path (each part escaped) + `?token=`. The only place a file URL is built; it is never shown in the address bar. */
export const documentFileUrl = ({ relativePath, token }: DocumentFileLink): string => `${env.docBaseUrl}/${DOCUMENT_FILES_PATH}/${escapedPath(relativePath)}?token=${encodeURIComponent(token)}`

/** The link the opening tab left for the document page, or `null` when there is none (the page was reloaded or opened by a copied address). */
export const readDocumentView = (relativePath: string): DocumentViewState | null => {
  try {
    const value: unknown = JSON.parse(localStorage.getItem(stateKey(relativePath)) ?? 'null')
    if (typeof value !== 'object' || value === null) return null
    const { token, fileName } = value as Partial<DocumentViewState>
    return typeof token === 'string' && token !== '' ? { relativePath, token, fileName: typeof fileName === 'string' ? fileName : '' } : null
  } catch {
    return null
  }
}

/** Removes the link of one document from `localStorage` once its page has read it, so the token is not left behind. */
export const forgetDocumentView = (relativePath: string): void => { localStorage.removeItem(stateKey(relativePath)) }

/**
 * Opens a document in a new browser tab at this app's own route, `/document/{relativePath}` (the OptionC eForms print pattern): the tab is opened at once (while the
 * click still counts, so no pop-up blocker stops it); when `load` answers, the link is left in `localStorage` for the page and the tab goes to the route. The address bar
 * shows the document's path but never the token or the API's address. The tab is closed again when `load` fails; it cannot reach this page (`opener` is cleared).
 */
export const openDocumentInNewTab = async (load: () => Promise<DocumentViewState>): Promise<void> => {
  const tab = window.open('', '_blank')
  if (tab) tab.opener = null
  try {
    const view = await load()
    localStorage.setItem(stateKey(view.relativePath), JSON.stringify({ token: view.token, fileName: view.fileName }))
    const url = `${window.location.origin}${DOCUMENT_VIEW_ROUTE}/${escapedPath(view.relativePath)}`
    if (tab) tab.location.href = url
    else window.open(url, '_blank', 'noopener')
  } catch (error) {
    tab?.close()
    throw error
  }
}

import { useEffect, useState } from 'react'
import { useParams } from 'react-router-dom'
import { EmptyState, FileFrame } from '@app/components/ui'
import { documentFileUrl, forgetDocumentView, readDocumentView } from '@app/utilities/documentFile'

/**
 * One admission paper on the whole tab, at `/document/{relativePath}` (the OptionC eForms print pattern): the checklist leaves the signed link in `localStorage`, this page
 * keeps it in its state and removes it at once, and the browser's own viewer shows the file in a frame. The address bar shows the path, never the token. A reload or a
 * copied address finds no link and asks to open the paper again from the checklist (a link works for 5 minutes).
 */
export default function DocumentViewPage() {
  //#region Hooks
  const relativePath = useParams()['*'] ?? ''
  //#endregion

  //#region States
  const [view] = useState(() => readDocumentView(relativePath))
  //#endregion

  //#region Effects
  useEffect(() => { forgetDocumentView(relativePath) }, [relativePath])
  useEffect(() => { if (view?.fileName) document.title = view.fileName }, [view])
  //#endregion

  //#region Render
  if (!view) return <EmptyState title="Document Not Available" description="Open the document again from the application checklist." />
  return <FileFrame id="frmDocument" src={documentFileUrl(view)} title={view.fileName || 'Document'} />
  //#endregion
}

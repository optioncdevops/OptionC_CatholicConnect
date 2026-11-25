import { FileDown } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Button, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { useCircularFileDownload } from '../../hooks/useCircular'

export interface CircularOpenButtonProps {
  id: string
  circularId: number
  title: string
  /** A circular without its file yet has nothing to open: the button is not shown. */
  hasFile: boolean
  /** The name the circular file is saved under (its original name). */
  fileName: string | undefined
  pageTitle: string
}

/** Open Circular on the view page: the PDF is read through the API with the token and saved by the browser under its original name. A failure shows the API's message. */
export function CircularOpenButton({ id, circularId, title, hasFile, fileName, pageTitle }: CircularOpenButtonProps) {
  //#region Hooks
  const { mutate: readFile, isPending } = useCircularFileDownload()
  //#endregion

  //#region Handlers
  const handleOpen = () => {
    readFile(circularId, {
      onSuccess: (file) => { saveFile(file, fileName ?? title) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  if (!hasFile) return null
  return (
    <Button id={id} variant="outline" startIcon={<Icon as={FileDown} />} loading={isPending} aria-label={`Open Circular ${title}`} onClick={handleOpen}>Open Circular</Button>
  )
  //#endregion
}

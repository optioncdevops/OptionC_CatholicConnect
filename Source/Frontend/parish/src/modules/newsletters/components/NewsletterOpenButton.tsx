import { ExternalLink, FileDown } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Button, Icon } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { useNewsletterIssueFileDownload } from '../hooks/useNewsletter'
import { isLinkNewsletter } from '../utils/newsletterUtils'

export interface NewsletterOpenButtonProps {
  id: string
  newsletterId: number
  title: string
  sourceType: number
  /** A file newsletter without its file yet has nothing to open: the button is not shown. */
  hasFile: boolean
  /** The external link of a link newsletter; a link newsletter without it has nothing to open: the button is not shown. */
  externalUrl: string | null | undefined
  /** The name the issue file is saved under (its original name). */
  fileName: string | undefined
  pageTitle: string
}

/**
 * Open of one newsletter on its view page: an external link opens in a new tab (`openInNewTab`); an issue file is read through the API with the token and saved by
 * the browser under its original name (as the Events flyer). A failure shows the API's message.
 */
export function NewsletterOpenButton({ id, newsletterId, title, sourceType, hasFile, externalUrl, fileName, pageTitle }: NewsletterOpenButtonProps) {
  //#region Hooks
  const { mutate: readFile, isPending } = useNewsletterIssueFileDownload()
  //#endregion

  //#region Functions
  const isLink = isLinkNewsletter(sourceType)
  const link = externalUrl ?? ''
  //#endregion

  //#region Handlers
  const handleOpen = () => {
    if (isLink) {
      openInNewTab(link)
      return
    }
    readFile(newsletterId, {
      onSuccess: (file) => { saveFile(file, fileName ?? title) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  if (isLink ? link === '' : !hasFile) return null
  return (
    <Button id={id} variant="outline" startIcon={<Icon as={isLink ? ExternalLink : FileDown} />} loading={isPending} aria-label={`Open ${title}`} onClick={handleOpen}>Open</Button>
  )
  //#endregion
}

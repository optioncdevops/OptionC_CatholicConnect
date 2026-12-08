import { ExternalLink, X } from '@app/components/icons/fontAwesome'
import { FormActions } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { linkHost } from '../../utils/jobSearchUtils'
import { JOB_SEARCH_HINTS } from '../../validators/JobSearch.validator'

export interface LeaveJobPortalModalProps {
  /** The employer's link answered by `OpenExternalLink`; `null` keeps the dialog closed. */
  url: string | null
  /** Continue: the page opens the link in a new tab (inside this click, so the browser does not block it). */
  onContinue: (url: string) => void
  onClose: () => void
}

/** "You Are Leaving Job Portal": the host of the employer's link, then Continue (opens it in a new tab) or Cancel. */
export function LeaveJobPortalModal({ url, onContinue, onClose }: LeaveJobPortalModalProps) {
  //#region Render
  return (
    <Modal id="dlgLeaveJobPortal" open={url !== null} onClose={onClose} title="You Are Leaving Job Portal">
      <Stack gap={4}>
        <Text>{JOB_SEARCH_HINTS.leaving}</Text>
        <Text id="txtExternalLinkHost" weight="semibold" breakWords>{linkHost(url ?? '')}</Text>
        <FormActions variant="inline">
          <Button id="btnContinueToWebsite" variant="primary" startIcon={<Icon as={ExternalLink} />} onClick={() => { if (url) onContinue(url) }}>Continue</Button>
          <Button id="btnCancelLeaveJobPortal" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </FormActions>
      </Stack>
    </Modal>
  )
  //#endregion
}

import { useState } from 'react'
import { Send, User, UsersRound, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FormActions } from '@app/components/form'
import { Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, ButtonNavbar, Icon, Modal } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useShareSurvey } from '../../hooks/useSurveys'
import type { SurveySummary } from '../../types/Survey.types'
import { toShareInput } from '../../utils/surveyUtils'
import { validateSurveyShare } from '../../validators/Survey.validator'
import { ShareDonorPicker } from './ShareDonorPicker'
import { ShareGroupPicker } from './ShareGroupPicker'

interface SendSurveyModalProps {
  /** The survey to send; `null` closes the dialog. */
  survey: SurveySummary | null
  pageTitle: string
  onClose: () => void
}

type RecipientTab = 'donors' | 'groups'

/** The pickers and buttons of the dialog; mounted only while the dialog is open, so every opening starts with nothing ticked. */
function SendSurveyForm({ survey, pageTitle, onClose }: { survey: SurveySummary; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const share = useShareSurvey()
  //#endregion

  //#region States
  const [tab, setTab] = useState<RecipientTab>('donors')
  const [donorIds, setDonorIds] = useState<number[]>([])
  const [groupIds, setGroupIds] = useState<number[]>([])
  //#endregion

  //#region Handlers
  const handleSend = () => {
    const problems = validateSurveyShare(donorIds.length, groupIds.length)
    if (problems.length > 0) {
      notify.error(pageTitle, problems)
      return
    }
    share.mutate(toShareInput(survey.surveyId, donorIds, groupIds), {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setDonorIds([])
        setGroupIds([])
      },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Text id="txtSendSurveyTitle" tone="muted">{survey.surveyTitle}</Text>
      <ButtonNavbar
        id="navSendSurvey"
        ariaLabel="Choose Recipients"
        items={[
          { key: 'donors', id: 'tabSendSurveyDonors', label: <>Donors <Badge tone="primary">{intToText(donorIds.length)}</Badge></>, icon: <Icon as={User} /> },
          { key: 'groups', id: 'tabSendSurveyGroups', label: <>Groups <Badge tone="primary">{intToText(groupIds.length)}</Badge></>, icon: <Icon as={UsersRound} /> },
        ]}
        value={tab}
        onChange={setTab}
      />
      <Show when={tab === 'donors'} fallback={<ShareGroupPicker surveyId={survey.surveyId} pageTitle={pageTitle} selected={groupIds} onChange={setGroupIds} />}>
        <ShareDonorPicker surveyId={survey.surveyId} pageTitle={pageTitle} selected={donorIds} onChange={setDonorIds} />
      </Show>
      <FormActions variant="inline">
        <Button id="btnSendSurvey" variant="primary" startIcon={<Icon as={Send} />} loading={share.isPending} onClick={handleSend}>Send</Button>
        <Button id="btnCancelSendSurvey" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Stack>
  )
  //#endregion
}

/**
 * Send Survey (legacy `share-survey` dialog, owner answer Q2 "do as legacy"): the organisation's donors and groups not yet sent the survey, in two
 * server-bound pickers (at most 100 donors and 50 groups); Send records the share and each new recipient gets a link (mail is off: the API says
 * so). The API's message is shown as a toast and the pickers are read again.
 */
export function SendSurveyModal({ survey, pageTitle, onClose }: SendSurveyModalProps) {
  return (
    <Modal id="dlgSendSurvey" open={survey !== null} onClose={onClose} title="Send Survey" size="lg">
      {survey && <SendSurveyForm survey={survey} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}

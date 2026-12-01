import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { FilePen, Save, ShieldCheck, Undo2, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormCheckbox, FormGrid, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, ConfirmDialog, Icon, Modal, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRevokeConsent, useSignConsent } from '../../hooks/useMyPortal'
import type { ConsentValues, MyFormation } from '../../types/MyPortal.types'
import { CONSENT_TONE, MY_PORTAL_TODAY } from '../../utils/myPortalUtils'
import { MY_PORTAL_FIELD_LIMITS, consentSchema } from '../../validators/MyPortal.validator'

const TITLE = 'Consent Form'

/** His consent to release evaluations and transcripts to the sponsor: Sign (tick, typed full name, date) or Revoke (releases are then blocked). */
export function ConsentCard({ formation }: { formation: MyFormation }) {
  //#region Hooks
  const sign = useSignConsent()
  const revoke = useRevokeConsent()
  //#endregion

  //#region States
  const [signing, setSigning] = useState(false)
  const [revoking, setRevoking] = useState(false)
  const [error, setError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => consentSchema(formation.name), [formation.name])
  const { control, handleSubmit, reset } = useForm<ConsentValues>({ resolver: zodResolver(schema), mode: 'onBlur', defaultValues: { agree: false, typedName: '', signedOn: MY_PORTAL_TODAY } })
  const { status, date } = formation.consent
  //#endregion

  //#region Effects
  useEffect(() => {
    if (signing) {
      reset({ agree: false, typedName: '', signedOn: MY_PORTAL_TODAY })
      setError(undefined)
    }
  }, [signing, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    sign.mutate(values.typedName.trim(), {
      onSuccess: (result) => { notify.result(TITLE, result); setSigning(false) },
      onError: (e) => { setError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })

  const handleRevoke = () => {
    revoke.mutate(undefined, {
      onSuccess: (result) => { notify.result(TITLE, result); setRevoking(false) },
      onError: (e) => { notify.failure(TITLE, e); setRevoking(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardConsent" title={TITLE} actions={<Icon as={ShieldCheck} />}>
      <Stack gap={3}>
        <Row gap={2} wrap>
          <Badge tone={CONSENT_TONE[status]} dot>{status}</Badge>
          <Show when={date}><Text size="sm" tone="muted">{status === 'Revoked' ? 'Revoked' : 'Signed'} On {formatDate(date)}</Text></Show>
        </Row>
        <Text size="sm" tone="muted">Your consent lets the seminary release your evaluations and transcripts to your sponsor.</Text>
        <Row gap={2}>
          <Show when={status !== 'Signed'}>
            <Button id="btnSignConsent" size="sm" startIcon={<Icon as={FilePen} />} onClick={() => { setSigning(true) }}>Sign</Button>
          </Show>
          <Show when={status === 'Signed'}>
            <Button id="btnRevokeConsent" size="sm" variant="outline" startIcon={<Icon as={Undo2} />} onClick={() => { setRevoking(true) }}>Revoke</Button>
          </Show>
        </Row>
      </Stack>
      <Modal
        id="dlgSignConsent"
        open={signing}
        onClose={() => { setSigning(false) }}
        title="Sign Consent Form"
        footer={(
          <>
            <Button id="btnSaveConsent" type="submit" form="formConsent" startIcon={<Icon as={Save} />} loading={sign.isPending}>Save</Button>
            <Button id="btnCancelConsent" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setSigning(false) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formConsent" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={TITLE}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={1}>
            <FormCheckbox control={control} id="chkConsentAgree" name="agree" label="I Consent To The Release Of My Evaluations And Transcripts To My Sponsor" required />
            <FormTextField control={control} id="txtConsentName" name="typedName" label="Full Name" placeholder={`Enter full name (${formation.name})`} maxLength={MY_PORTAL_FIELD_LIMITS.name} autoFocus required />
            <FormTextField control={control} id="dtpConsentDate" name="signedOn" label="Date" type="date" placeholder="Select date" required disabled />
          </FormGrid>
        </Form>
      </Modal>
      <ConfirmDialog
        id="dlgRevokeConsent"
        open={revoking}
        title="Revoke Consent"
        message="New evaluations and transcripts cannot be released to your sponsor while consent is revoked."
        confirmLabel="Revoke"
        tone="warning"
        confirmIcon={<Icon as={Undo2} />}
        loading={revoke.isPending}
        onConfirm={handleRevoke}
        onCancel={() => { setRevoking(false) }}
      />
    </PrimaryCard>
  )
  //#endregion
}

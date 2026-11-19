import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Heart, Mail } from 'lucide-react'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { ApiError } from '@app/config/httpClient'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormTextField, FormTextarea } from '@app/components/form'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDonate, usePublicEvent } from '../hooks/usePublicEvents'
import type { PledgeFormValues } from '../types/PublicEvent.types'
import { canDonate, emptyPledge, eventIdFromQuery, landingPath, toPledgeInput } from '../utils/publicEventUtils'
import { PLEDGE_LIMITS, pledgeSchema } from '../validators/PublicEvent.validator'

const PAGE_TITLE = 'Donate Now'

/**
 * Donate Now (`/donate?eventId=12`, open to anyone like the landing page: the id on the query string is the public link, the one exception to rule F-22): a visitor of a fund-raising
 * event promises an amount with a name, an e-mail address and an optional message. Nothing is charged: the organiser sees the pledge in the Pledges tab of Donations. The page
 * checks the event first (public, fund-raising, takes donations, not completed); the API checks it again and refuses a repeat from the same e-mail address within the hour.
 * A saved pledge shows the API's thank-you message.
 */
export default function DonatePledgePage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const donate = useDonate()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const event = usePublicEvent(eventId)
  const [formError, setFormError] = useState<string>()
  const [thanks, setThanks] = useState<string>()
  /** The API answers 404 for an event that does not exist and for one that is not open to the public: one message, not one error per call. */
  const notOpen = event.error instanceof ApiError && event.error.status === 404
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<PledgeFormValues>({ resolver: zodResolver(pledgeSchema), defaultValues: emptyPledge() })
  //#endregion

  //#region Handlers
  const goBack = () => { void navigate(eventId === undefined ? '/' : landingPath(eventId)) }

  const onValid = async (values: PledgeFormValues) => {
    if (eventId === undefined) return
    setFormError(undefined)
    try {
      const result = await donate.mutateAsync(toPledgeInput(eventId, values))
      notify.result(PAGE_TITLE, result)
      setThanks(result.statusMessage)
      reset(emptyPledge())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<PledgeFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  const detail = event.data
  const available = detail !== undefined && canDonate(detail)
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button id="btnBackToEvent" variant="outline" onClick={goBack}>Back To Event</Button>} />
      <Show when={eventId === undefined}>
        <EmptyState title="Event Not Found" description="Open an event from Find Events." action={<Button id="btnDonateFindEvents" onClick={() => { void navigate('/') }}>Find Events</Button>} />
      </Show>
      <Show when={notOpen}>
        <EmptyState title="Event Not Open" description="This event is not open to the public, or the link is not correct. Open an event from Find Events." action={<Button id="btnDonateNotOpenFindEvents" onClick={() => { void navigate('/') }}>Find Events</Button>} />
      </Show>
      <Show when={event.error && !notOpen}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(event.error)}</Alert>
      </Show>
      <Show when={event.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={detail !== undefined && !available}>
        <EmptyState title="This Event Does Not Take Donations" description="Donations are not open for this event right now." action={<Button id="btnDonateBack" onClick={goBack}>Back To Event</Button>} />
      </Show>
      <Show when={available && thanks !== undefined}>
        <PrimaryCard title="Thank You">
          <Stack gap={4}>
            <Text id="txtPledgeThanks" size="lg" weight="semibold">{thanks}</Text>
            <Text tone="muted">Your promise was passed to the organiser of {detail?.name}. Nothing has been charged.</Text>
            <Button id="btnDonateDone" onClick={goBack}>Back To Event</Button>
          </Stack>
        </PrimaryCard>
      </Show>
      <Show when={available && thanks === undefined}>
        <Form id="formPledge" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <FormRequiredNote id="txtPledgeRequiredNote" />
          <FormSection id="sectionPledge" title={detail?.name ?? PAGE_TITLE} description={`Promise an amount in ${detail?.currencyCode ?? ''}. Nothing is charged now: the organiser of the event sees your pledge.`}>
            <FormGrid cols={2}>
              <FormTextField control={control} id="txtPledgeFirstName" name="firstName" label="First Name" autoFocus required placeholder="Enter first name" autoComplete="given-name" maxLength={PLEDGE_LIMITS.nameMax} />
              <FormTextField control={control} id="txtPledgeLastName" name="lastName" label="Last Name" required placeholder="Enter last name" autoComplete="family-name" maxLength={PLEDGE_LIMITS.nameMax} />
              <FormTextField control={control} id="txtPledgeEmail" name="email" label="Email" type="email" required placeholder="Enter email" autoComplete="email" maxLength={PLEDGE_LIMITS.emailMax} startIcon={<Icon as={Mail} />} />
              <FormTextField control={control} id="txtPledgeAmount" name="amount" label="Pledged Amount" type="number" required placeholder="Enter amount" min={PLEDGE_LIMITS.amountMin} max={PLEDGE_LIMITS.amountMax} step={0.01} hint={`In ${detail?.currencyCode ?? ''}, from 1.00.`} />
            </FormGrid>
            <FormGrid cols={1}>
              <FormTextarea control={control} id="txtaPledgeMessage" name="message" label="Message" placeholder="Enter a message for the organiser" maxLength={PLEDGE_LIMITS.messageMax} showCount />
            </FormGrid>
          </FormSection>
          <FormActions variant="inline">
            <Button id="btnPledgeSubmit" type="submit" startIcon={<Icon as={Heart} />} loading={isSubmitting}>Donate Now</Button>
            <Button id="btnPledgeCancel" variant="outline" onClick={goBack}>Cancel</Button>
          </FormActions>
        </Form>
      </Show>
    </Stack>
  )
  //#endregion
}

import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { HandHeart, Send } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Grid, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, PrimaryCard, SecondaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCommunicationAction, usePrayers } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'
import type { PrayerRequestFormValues } from '../../types/CommunicationCenter.types'
import {
  COMMUNICATION_PAGE_SIZE, emptyPrayerRequest, isStillValid, PRAYER_CATEGORY_OPTIONS, PRAYER_VISIBILITY_OPTIONS, prayerText, prayerVisibilityLabel, toPrayerRequestInput,
} from '../../utils/communicationCenterUtils'
import { COMMUNICATION_FIELD_LIMITS, prayerRequestSchema } from '../../validators/CommunicationCenter.validator'

/** The first page of each prayer list. */
const FIRST_PAGE = { pageNumber: 1, pageSize: COMMUNICATION_PAGE_SIZE }

/** Submit a prayer request, my prayer requests, the parish prayer wall with "I Prayed", and the clergy-only requests (hidden for a member, whom the API refuses). */
export default function PrayerRequestsTab({ pageTitle }: { pageTitle: string }) {
  //#region Hooks
  const wall = usePrayers('GetPrayerWall', FIRST_PAGE)
  const mine = usePrayers('GetMyPrayerRequests', FIRST_PAGE)
  const clergy = usePrayers('GetClergyPrayerRequests', FIRST_PAGE)
  const submit = useCommunicationAction(communicationCenterService.savePrayer)
  const prayed = useCommunicationAction(communicationCenterService.togglePrayed)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<PrayerRequestFormValues>({ resolver: zodResolver(prayerRequestSchema), defaultValues: emptyPrayerRequest() })
  //#endregion

  //#region Handlers
  const handleValid = async (values: PrayerRequestFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await submit.mutateAsync(toPrayerRequestInput(values)))
      reset(emptyPrayerRequest())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PrayerRequestFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const togglePrayed = (id: number) => {
    prayed.mutate(id, { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Render
  const wallRows = wall.data?.items ?? []
  const mineRows = mine.data?.items ?? []
  const clergyRows = clergy.data?.items ?? []

  return (
    <Grid cols={2}>
      <Stack gap={4}>
        <Form id="formPrayerRequest" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
          <FormSection id="sectionPrayerRequest" title="Submit A Prayer Request" icon={<Icon as={HandHeart} />}>
            {/* Inline in the form, at the right edge under the section title. */}
            <Row justify="end"><FormRequiredNote id="txtPrayerRequiredNote" placement="inline" /></Row>
            <FormGrid cols={2}>
              <FormTextField control={control} id="txtPrayFor" name="prayFor" label="Pray For" placeholder="Enter pray for (for example my mother, Margaret)" maxLength={COMMUNICATION_FIELD_LIMITS.prayFor} />
              <FormSelect control={control} id="ddlPrayerCategory" name="category" label="Category" required placeholder="Select category" options={PRAYER_CATEGORY_OPTIONS} clearable={false} />
            </FormGrid>
            <FormTextarea control={control} id="txtaIntention" name="intention" label="Your Intention" required placeholder="Share as much or as little as you like" rows={4} maxLength={COMMUNICATION_FIELD_LIMITS.intention} showCount />
            <FormGrid cols={2}>
              <FormSelect control={control} id="ddlPrayerVisibility" name="visibility" label="Who May See It" required placeholder="Select who may see it" options={PRAYER_VISIBILITY_OPTIONS} clearable={false} searchable={false} />
              <FormTextField control={control} id="dtpValidUntil" name="validUntil" label="Valid Until" type="date" required placeholder="Select valid until" hint="The chosen people see the request until this date." />
            </FormGrid>
            <FormCheckbox control={control} id="chkIncludeAtMass" name="includeAtMass" label="Also Include In The Prayers Of The Faithful At Sunday Mass" />
            <FormCheckbox control={control} id="chkPriestContact" name="priestContact" label="I Would Like A Priest To Contact Me" />
          </FormSection>
          <FormActions>
            <Button id="btnSubmitPrayerRequest" type="submit" startIcon={<Icon as={Send} />} loading={isSubmitting}>Save</Button>
            <Button id="btnCancelPrayerRequest" variant="outline" onClick={() => { reset(emptyPrayerRequest()) }}>Cancel</Button>
          </FormActions>
        </Form>
        <PrimaryCard id="cardMyPrayerRequests" title="My Prayer Requests">
          {mine.isLoading && <Skeleton height="lg" />}
          {mine.error && <Alert tone="danger" title={pageTitle}>{errorMessage(mine.error)}</Alert>}
          {mine.data && mineRows.length === 0 && <EmptyState compact title="No Prayer Requests" description="Your prayer requests are listed here." />}
          {mineRows.length > 0 && (
            <RowList
              id="rowMyPrayer"
              items={mineRows.map((m) => ({
                id: String(m.id),
                primary: prayerText(m),
                secondary: `${formatDate(m.createdAt)}, ${prayerVisibilityLabel(m.visibility)}, valid until ${formatDate(m.validUntil)}`,
                badge: <Badge tone={isStillValid(m.validUntil) ? 'info' : 'neutral'}>{isStillValid(m.validUntil) ? `${String(m.prayedCount)} Praying` : 'Expired'}</Badge>,
              }))}
            />
          )}
        </PrimaryCard>
      </Stack>
      <PrimaryCard id="cardPrayerWall" title="Parish Prayer Wall" description={`Tap "I Prayed" to let someone know the parish is praying with them. ${String(wall.data?.totalCount ?? 0)} requests.`}>
        <Stack gap={3}>
          {wall.isLoading && <Skeleton height="lg" />}
          {wall.error && <Alert tone="danger" title={pageTitle}>{errorMessage(wall.error)}</Alert>}
          {wall.data && wallRows.length === 0 && <EmptyState compact title="No Prayer Requests" description="Requests shared on the prayer wall are listed here." icon={<Icon as={HandHeart} />} />}
          {wallRows.map((w) => (
            <SecondaryCard key={w.id} id={`cardPrayer${String(w.id)}`}>
              <Stack gap={2}>
                <Text size="md">{prayerText(w)}</Text>
                <Row justify="between" wrap>
                  <Row gap={2} wrap>
                    <Text size="xs" tone="muted">{`${w.requestedBy}, ${formatDate(w.createdAt)}`}</Text>
                    <Badge tone="primary">{w.category}</Badge>
                    <Text size="xs" tone="muted">{`${String(w.prayedCount)} praying, until ${formatDate(w.validUntil)}`}</Text>
                  </Row>
                  <Button id={`btnPrayed${String(w.id)}`} size="sm" variant={w.prayedByMe ? 'primary' : 'outline'} startIcon={<Icon as={HandHeart} />} loading={prayed.isPending && prayed.variables === w.id} onClick={() => { togglePrayed(w.id) }}>{w.prayedByMe ? 'Prayed' : 'I Prayed'}</Button>
                </Row>
              </Stack>
            </SecondaryCard>
          ))}
        </Stack>
      </PrimaryCard>
      {!clergy.error && (
        <PrimaryCard id="cardClergyRequests" title="Clergy Only Requests" description="Shared with the parish clergy, until the Valid Until date.">
          {clergy.isLoading && <Skeleton height="lg" />}
          {clergy.data && clergyRows.length === 0 && <EmptyState compact title="No Clergy Only Requests" description="Requests shared with the clergy are listed here." />}
          {clergyRows.length > 0 && (
            <RowList
              id="rowClergyRequest"
              items={clergyRows.map((k) => ({
                id: String(k.id),
                primary: prayerText(k),
                secondary: `${k.requestedBy}, ${k.category}, ${formatDate(k.createdAt)}, valid until ${formatDate(k.validUntil)}${k.priestContact ? ', asks for a priest to call' : ''}${k.includeAtMass ? ', include at Sunday Mass' : ''}`,
                badge: <Badge tone={isStillValid(k.validUntil) ? 'info' : 'neutral'}>{isStillValid(k.validUntil) ? `Until ${formatDate(k.validUntil)}` : 'Expired'}</Badge>,
              }))}
            />
          )}
        </PrimaryCard>
      )}
    </Grid>
  )
  //#endregion
}

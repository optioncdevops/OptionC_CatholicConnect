import { useMemo, useState } from 'react'
import { CreditCard, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormCheckbox, FormCheckboxGroup, FormGrid, FormNativeSelect, FormRadioGroup, FormRequiredNote, FormSection, FormTextField, FormTextarea,
  SegmentedControl,
} from '@app/components/form'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, LinkButton, PageSpinner, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, toInputTime, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDonationForm, useSaveDonation } from '../hooks/useGiving'
import type { AmountChoice, DonationFormValues, PaymentOutcome } from '../types/Giving.types'
import {
  AMOUNT_OPTIONS, DAY_OF_MONTH_OPTIONS, FREQUENCY_OPTIONS, GIVING_PATHS, WEEKDAY_OPTIONS, categoryOptions, chosenAmount, emptyDonationForm, groupOptions,
  payAsOptions, savedFromError, targetFromState, toDonationInput,
} from '../utils/givingUtils'
import { FREQUENCY_IDS, GIVING_FIELD_LIMITS, GIVING_MESSAGES, PAY_AS_IDS, donationSchema, isRecurringFrequency } from '../validators/Giving.validator'
import { PaymentResultModal } from './partials/PaymentResultModal'

const PAGE_TITLE = 'Make Donation'

/**
 * Make Donation (`/donation`, Donor, no menu row as in the legacy; the target in `location.state`: `{ eventId }` or `{ organizationId }`; the
 * page is usable when the role may use My Giving). The header of the event (or only the organisation), the amount ($100 / $200 / $500 / Other),
 * the frequency with its date fields (an organisation donation is always one-time and names a category), Pay As Individual or one of the donor's
 * joined groups, the prayer intention. Pay sends the donation; the server charges a one-time donation at once through its payment gateway and
 * creates the instalments of a schedule as Pending. The API's message is shown in a toast and in the Payment Details dialog; closing it goes
 * back. Pay is disabled when the organisation cannot take payments. The event's in-kind items are pledged on the pledge page.
 */
export default function MakeDonationPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const access = useFeatureAccess(GIVING_PATHS.access)
  const target = useMemo(() => targetFromState(routeState), [routeState])
  const form = useDonationForm(target)
  const save = useSaveDonation()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [outcome, setOutcome] = useState<PaymentOutcome | null>(null)
  const today = todayIsoDate()
  const isOrganization = target !== undefined && 'organizationId' in target
  const groups = form.data?.groups ?? []
  //#endregion

  //#region Form
  const schema = useMemo(() => donationSchema(today, isOrganization), [today, isOrganization])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<DonationFormValues>({ resolver: zodResolver(schema), defaultValues: emptyDonationForm(today) })
  const amountChoice = useWatch({ control, name: 'amountChoice' })
  const frequency = useWatch({ control, name: 'frequency' })
  const donorTypeId = useWatch({ control, name: 'donorTypeId' })
  const hasPrayer = useWatch({ control, name: 'hasPrayer' })
  //#endregion

  //#region Handlers
  const handleAmount = (value: AmountChoice) => { setValue('amountChoice', value, { shouldValidate: false }) }

  const handleValid = async (values: DonationFormValues) => {
    if (!target) return
    setFormError(undefined)
    const amount = chosenAmount(values)
    try {
      const result = await save.mutateAsync(toDonationInput(target, values))
      notify.result(PAGE_TITLE, result)
      setOutcome({ title: PAGE_TITLE, message: result.statusMessage, saved: result.data, amount })
    } catch (e) {
      const saved = savedFromError(e)
      if (saved) {
        notify.failure(PAGE_TITLE, e)
        setOutcome({ title: PAGE_TITLE, message: errorMessage(e), saved, amount })
      } else {
        setFormError(errorMessage(e))
      }
    }
  }

  const handleInvalid = (errors: FieldErrors<DonationFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(-1) }

  const handleCloseResult = () => {
    setOutcome(null)
    void navigate(-1)
  }

  const handlePledge = () => {
    if (form.data) void navigate(GIVING_PATHS.pledge, { state: { eventId: form.data.header.eventId } })
  }
  //#endregion

  //#region Render
  if (!target) return <Navigate to={GIVING_PATHS.subscription} replace />
  if (form.isLoading) return <PageSpinner />

  const header = form.data?.header
  const canPay = form.data?.canPay === true

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={form.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(form.error)}</Alert>
      </Show>
      {header && (
        <>
          <PrimaryCard title={header.isOrganizationDonation ? 'Organization Info' : 'Event Info'}>
            <Grid cols={3}>
              <Show when={!header.isOrganizationDonation}>
                <Fact id="txtEventName" label="Event Name" value={header.eventName} />
              </Show>
              <Fact id="txtOrganizationName" label="Organization" value={header.organizationName} />
              <Show when={!header.isOrganizationDonation}>
                <Fact id="txtEventStartDate" label="Start Date" value={`${formatDate(header.startDate)} ${toInputTime(header.startTime)}`.trim()} />
                <Fact id="txtEventEndDate" label="End Date" value={`${formatDate(header.endDate)} ${toInputTime(header.endTime)}`.trim()} />
                <Fact id="txtEventLocation" label="Location" value={header.location} />
                <Fact id="txtEventDescription" label="Description" value={header.description} multiline />
              </Show>
            </Grid>
            <Show when={header.hasItems}>
              <LinkButton id="lnkPledgeInKind" onClick={handlePledge}>Pledge In-Kind Gifts</LinkButton>
            </Show>
          </PrimaryCard>
          <Show when={!canPay}>
            <Alert tone="warning" title={PAGE_TITLE}>{GIVING_MESSAGES.paymentNotAvailable}</Alert>
          </Show>
          <Form id="formDonation" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
            <FormRequiredNote id="txtRequiredNote" />
            <FormSection id="sectionAmount" title="Amount">
              <SegmentedControl id="rdoAmount" label="Amount" options={AMOUNT_OPTIONS} value={amountChoice} onChange={handleAmount} />
              <Show when={amountChoice === 'other'}>
                <FormGrid>
                  <FormTextField
                    id="txtOtherAmount"
                    control={control}
                    name="otherAmount"
                    label="Amount"
                    type="number"
                    required
                    autoFocus
                    min={GIVING_FIELD_LIMITS.amountMin}
                    max={GIVING_FIELD_LIMITS.amountMax}
                    step={0.01}
                    placeholder="Enter amount"
                  />
                </FormGrid>
              </Show>
            </FormSection>
            <Show when={!isOrganization}>
              <FormSection id="sectionFrequency" title="Donation Frequency">
                <FormGrid>
                  <FormNativeSelect id="ddlDonationFrequency" control={control} name="frequency" label="Donation Frequency" required placeholder="Select donation frequency" options={[...FREQUENCY_OPTIONS]} />
                  <Show when={frequency === FREQUENCY_IDS.scheduled}>
                    <FormTextField id="dtpTransactionOn" control={control} name="transactionOn" label="Date" type="date" required min={today} placeholder="Select date" />
                  </Show>
                  <Show when={isRecurringFrequency(frequency)}>
                    <FormTextField id="dtpEffectiveFrom" control={control} name="effectiveFrom" label="Effective From" type="date" required min={today} placeholder="Select effective from" />
                    <FormTextField id="dtpAuthorizedUntil" control={control} name="authorizedUntil" label="Authorized Until Date" type="date" required min={today} placeholder="Select authorized until date" />
                  </Show>
                  <Show when={frequency === FREQUENCY_IDS.monthly || frequency === FREQUENCY_IDS.annual}>
                    <FormNativeSelect id="ddlChooseDate" control={control} name="dayOfMonth" label="Choose Date" required placeholder="Select choose date" options={[...DAY_OF_MONTH_OPTIONS]} />
                  </Show>
                </FormGrid>
                <Show when={frequency === FREQUENCY_IDS.weekly}>
                  <FormCheckboxGroup id="chkWeekDays" control={control} name="weekDays" legend="Post Payment On These Days" required inline options={[...WEEKDAY_OPTIONS]} />
                </Show>
              </FormSection>
            </Show>
            <FormSection id="sectionPayAs" title="Pay As">
              <FormRadioGroup id="rdoPayAs" control={control} name="donorTypeId" legend="Pay As" inline options={payAsOptions(groups.length > 0)} />
              <FormGrid>
                <Show when={donorTypeId === PAY_AS_IDS.group}>
                  <FormNativeSelect id="ddlGroup" control={control} name="groupId" label="Group" required placeholder="Select group" options={groupOptions(groups)} />
                </Show>
                <Show when={isOrganization}>
                  <FormNativeSelect id="ddlCategory" control={control} name="categoryId" label="Category" required placeholder="Select category" options={categoryOptions(form.data?.categories ?? [])} />
                </Show>
              </FormGrid>
            </FormSection>
            <FormSection id="sectionPrayer" title="Prayer Intentions">
              <FormCheckbox id="chkPrayerIntention" control={control} name="hasPrayer" label="Add A Prayer Intention" />
              <Show when={hasPrayer}>
                <FormGrid cols={1}>
                  <FormTextarea id="txtaPrayerIntention" control={control} name="prayerIntention" label="Prayer Intention" placeholder="Enter prayer intention" maxLength={GIVING_FIELD_LIMITS.prayerIntention} showCount />
                </FormGrid>
              </Show>
            </FormSection>
            <FormActions>
              <Show when={access.canWrite}>
                <Button id="btnPay" type="submit" variant="primary" startIcon={<Icon as={CreditCard} />} loading={isSubmitting} disabled={!canPay}>Pay</Button>
              </Show>
              <Button id="btnCancelDonation" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
            </FormActions>
          </Form>
        </>
      )}
      <PaymentResultModal outcome={outcome} onClose={handleCloseResult} />
    </Stack>
  )
  //#endregion
}

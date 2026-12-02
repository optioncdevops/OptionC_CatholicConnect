import { useEffect, useMemo, useState } from 'react'
import { CreditCard, Save, X, Church, DollarSign, Repeat, UserRound } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, SegmentedControl } from '@app/components/form'
import { FormCheckbox, FormCheckboxGroup, FormRadioGroup, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, LinkButton, PageSpinner, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, toInputTime, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDonationEventImages, useDonationForm, useFetchDonationSurvey, useSaveDonation, useSchedule, useUpdateSchedule } from '../hooks/useGiving'
import { PaymentMethodModal } from '../components/PaymentMethodModal'
import type { AmountChoice, DonationFormValues, DonationSaved, DonationSurvey, PaymentOutcome } from '../types/Giving.types'
import type { PaymentMethodFields, PaymentMethodSubmitResult } from '../types/PaymentMethod.types'
import {
  AMOUNT_OPTIONS, DAY_OF_MONTH_OPTIONS, FREQUENCY_OPTIONS, GIVING_PATHS, WEEKDAY_OPTIONS, categoryOptions, chosenAmount, editFrequencyOptions, emptyDonationForm,
  groupOptions, isServerFailure, liveSurveyQuestions, payAsOptions, savedFromError, scheduleKeyFromState, targetFromState, toDonationInput, toDonationValues, toScheduleFormValues,
} from '../utils/givingUtils'
import { NEW_PAYMENT_CHOICE, NO_PAYMENT, failedReasonFromError, newAccountLabel, toPaymentChoice } from '../utils/paymentMethodUtils'
import { FREQUENCY_IDS, GIVING_FIELD_LIMITS, GIVING_MESSAGES, PAY_AS_IDS, authorizedUntilBounds, donationSchema, isRecurringFrequency, needsPayment } from '../validators/Giving.validator'
import { DonationEventImageTile } from './partials/DonationEventImageTile'
import { DonationPaymentSection } from './partials/DonationPaymentSection'
import { DonationSurveyModal } from './partials/DonationSurveyModal'
import { PaymentResultModal } from './partials/PaymentResultModal'

const PAGE_TITLE = 'Make Donation'

/**
 * Make Donation (`/donation`, Donor, no menu row as in the legacy; the page is usable when the role may use My Giving). `location.state`:
 * `{ eventId }` or `{ organizationId }` for a new donation, `{ scheduleId }` (My Giving, Edit) or `{ donationId }` (My Commitments, a money
 * pledge) for an edit. The header of the event (or only the organisation), the amount ($100 / $200 / $500 / Other), the frequency with its date
 * fields (an organisation donation is always one-time and names a category), Pay As Individual or one of the donor's joined groups, the prayer
 * intention, and the Payment Method: one of the donor's saved methods of the organisation or a new card or checking account typed in the add
 * dialog (sent with the donation, kept nowhere in the browser and dropped after the submit). Pay sends a new donation: the server charges a
 * one-time donation at once through MattMoney and creates the instalments of a schedule as Pending (charged later to the Primary method). In
 * edit mode the form is filled from the record and Update changes it in place (only a money pledge may become One Time (Immediate), which is
 * paid now and then needs a Payment Method). The API's message is shown in a toast and, for a payment, in the Payment Details dialog; closing it opens
 * the survey the event offers (Submit or Skip, phase 5) and then goes back. Pay and Update are disabled when the organisation cannot take payments or the record can no longer be changed.
 */
export default function MakeDonationPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const access = useFeatureAccess(GIVING_PATHS.access)
  const target = useMemo(() => targetFromState(routeState), [routeState])
  const scheduleKey = useMemo(() => (target ? undefined : scheduleKeyFromState(routeState)), [routeState, target])
  const form = useDonationForm(target)
  const schedule = useSchedule(scheduleKey)
  const save = useSaveDonation()
  const update = useUpdateSchedule()
  const fetchSurvey = useFetchDonationSurvey()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [outcome, setOutcome] = useState<PaymentOutcome | null>(null)
  const [closing, setClosing] = useState(false)
  const [survey, setSurvey] = useState<DonationSurvey | null>(null)
  /** The new card or bank account typed in the add dialog for this donation (memory only, dropped after the submit). */
  const [newMethod, setNewMethod] = useState<PaymentMethodFields | null>(null)
  const today = todayIsoDate()
  const isEdit = scheduleKey !== undefined
  const isOrganization = target !== undefined && 'organizationId' in target
  const data = isEdit ? schedule.data : form.data
  const loadError = isEdit ? schedule.error : form.error
  const groups = data?.groups ?? []
  const isEditable = !isEdit || schedule.data?.isEditable === true
  const eventImages = useDonationEventImages(data && data.header.eventId > 0 ? data.header.eventId : undefined)
  //#endregion

  //#region Form
  const schema = useMemo(() => donationSchema(today, isOrganization, isEdit), [today, isOrganization, isEdit])
  const { control, handleSubmit, reset, setValue, formState: { isSubmitting } } = useForm<DonationFormValues>({ resolver: zodResolver(schema), defaultValues: emptyDonationForm(today) })
  const amountChoice = useWatch({ control, name: 'amountChoice' })
  const frequency = useWatch({ control, name: 'frequency' })
  const effectiveFrom = useWatch({ control, name: 'effectiveFrom' })
  const untilBounds = authorizedUntilBounds(frequency, effectiveFrom, today)
  const donorTypeId = useWatch({ control, name: 'donorTypeId' })
  const hasPrayer = useWatch({ control, name: 'hasPrayer' })
  const paymentChoice = useWatch({ control, name: 'paymentChoice' })
  const chargedFrequency = isOrganization ? FREQUENCY_IDS.oneTime : frequency
  const hasPayment = needsPayment(isEdit, chargedFrequency)
  const isAddingMethod = hasPayment && paymentChoice === NEW_PAYMENT_CHOICE && newMethod === null
  //#endregion

  //#region Effects
  useEffect(() => {
    if (schedule.data) reset(toScheduleFormValues(schedule.data.schedule, today))
  }, [schedule.data, reset, today])
  //#endregion

  //#region Handlers
  const handleAmount = (value: AmountChoice) => { setValue('amountChoice', value, { shouldValidate: false }) }

  /** Shows the payment answer of a pay-now (a new one-time donation or a money pledge paid now) in the Payment Details dialog. */
  const showPayment = (message: string, saved: DonationSaved | undefined, amount: number) => { setOutcome({ title: PAGE_TITLE, message, saved, amount }) }

  /** The new details typed in the add dialog are kept for the donation (nothing is sent until Pay or Update). */
  const handleNewMethod = (fields: PaymentMethodFields): Promise<PaymentMethodSubmitResult> => {
    setNewMethod(fields)
    return Promise.resolve({ saved: true })
  }

  /** Closing the add dialog without details leaves Payment Method unchosen. */
  const handleCloseNewMethod = () => {
    if (newMethod === null) setValue('paymentChoice', '', { shouldValidate: false })
  }

  /** Drops the new card or bank account after a submit, whatever the answer: it is typed again for a new try. */
  const forgetNewMethod = () => {
    save.reset()
    update.reset()
    if (newMethod !== null) {
      setNewMethod(null)
      setValue('paymentChoice', '', { shouldValidate: false })
    }
  }

  const handleValid = async (values: DonationFormValues) => {
    setFormError(undefined)
    const amount = chosenAmount(values)
    const paysNow = isEdit ? values.frequency === FREQUENCY_IDS.oneTime : true
    const payment = needsPayment(isEdit, isOrganization ? FREQUENCY_IDS.oneTime : values.frequency) ? toPaymentChoice(values.paymentChoice, newMethod) : NO_PAYMENT
    try {
      if (scheduleKey) {
        const result = await update.mutateAsync({ key: scheduleKey, input: toDonationValues(values, payment) })
        notify.result(PAGE_TITLE, result)
        if (paysNow) showPayment(result.statusMessage, result.data, amount)
        else void navigate(-1)
      } else if (target) {
        const result = await save.mutateAsync(toDonationInput(target, values, payment))
        notify.result(PAGE_TITLE, result)
        showPayment(result.statusMessage, result.data, amount)
      }
    } catch (e) {
      const saved = savedFromError(e)
      const failedReason = failedReasonFromError(e)
      if (saved) {
        notify.failure(PAGE_TITLE, e)
        showPayment(errorMessage(e), saved, amount)
      } else if (failedReason) {
        notify.failure(PAGE_TITLE, e)
        setOutcome({ title: PAGE_TITLE, message: errorMessage(e), failedReason, amount })
      } else {
        if (isServerFailure(e)) notify.failure(PAGE_TITLE, e)
        setFormError(errorMessage(e))
      }
    } finally {
      forgetNewMethod()
    }
  }

  const handleInvalid = (errors: FieldErrors<DonationFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(-1) }

  /** Closing the payment result of an event donation reads the survey the event offers (legacy): when one is offered it opens, else the page goes back. */
  const handleCloseResult = async () => {
    const eventId = data?.header.eventId ?? 0
    if (eventId > 0) {
      setClosing(true)
      try {
        const offered = (await fetchSurvey(eventId)).data
        if (offered && liveSurveyQuestions(offered).length > 0) {
          setOutcome(null)
          setSurvey(offered)
          return
        }
      } catch (e) {
        notify.failure(PAGE_TITLE, e)
      } finally {
        setClosing(false)
      }
    }
    setOutcome(null)
    void navigate(-1)
  }

  const handleCloseSurvey = () => {
    setSurvey(null)
    void navigate(-1)
  }

  const handlePledge = () => {
    if (data) void navigate(GIVING_PATHS.pledge, { state: { eventId: data.header.eventId } })
  }
  //#endregion

  //#region Render
  if (!target && !scheduleKey) return <Navigate to={GIVING_PATHS.subscription} replace />
  if (form.isLoading || schedule.isLoading) return <PageSpinner />

  const header = data?.header
  const canPay = data?.canPay === true
  const frequencyOptions = schedule.data ? editFrequencyOptions(schedule.data.schedule.isMoneyPledge) : [...FREQUENCY_OPTIONS]

  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={loadError}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(loadError)}</Alert>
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
            <Show when={(eventImages.data ?? []).length > 0}>
              <Grid cols={4}>
                {(eventImages.data ?? []).map((image, index) => (
                  <DonationEventImageTile key={image.eventImageId} eventId={header.eventId} imageId={image.eventImageId} caption={`Image ${String(index + 1)}`} />
                ))}
              </Grid>
            </Show>
            <Show when={header.hasItems && !isEdit}>
              <LinkButton id="lnkPledgeInKind" onClick={handlePledge}>Pledge In-Kind Gifts</LinkButton>
            </Show>
          </PrimaryCard>
          <Show when={!canPay}>
            <Alert tone="warning" title={PAGE_TITLE}>{GIVING_MESSAGES.paymentNotAvailable}</Alert>
          </Show>
          <Show when={!isEditable}>
            <Alert tone="warning" title={PAGE_TITLE}>{GIVING_MESSAGES.scheduleNotEditable}</Alert>
          </Show>
          <Form id="formDonation" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
            <FormRequiredNote id="txtRequiredNote" />
            {/* The panels of the form two to a row (owner, 2026-11-25: combine the panels, keep them): Amount and Donation Frequency, then Pay As and Prayer Intentions. */}
            <Grid cols={2}>
              <FormSection id="sectionAmount" icon={<Icon as={DollarSign} />} title="Amount">
                <SegmentedControl id="rdoAmount" label="Amount" options={AMOUNT_OPTIONS} value={amountChoice} onChange={handleAmount} />
                <Show when={amountChoice === 'other'}>
                  <FormGrid>
                    <FormTextField
                      id="txtOtherAmount"
                      control={control}
                      name="otherAmount"
                      label="Amount"
                      inputFormat="money"
                      startSymbol="$"
                      required
                      autoFocus
                      placeholder="Enter amount"
                    />
                  </FormGrid>
                </Show>
              </FormSection>
              <Show when={!isOrganization}>
                <FormSection id="sectionFrequency" icon={<Icon as={Repeat} />} title="Donation Frequency">
                  <FormGrid>
                    <FormSelect id="ddlDonationFrequency" control={control} name="frequency" label="Donation Frequency" required placeholder="Select donation frequency" options={frequencyOptions} clearable={false} searchable={false} />
                    <Show when={frequency === FREQUENCY_IDS.scheduled}>
                      <FormTextField id="dtpTransactionOn" control={control} name="transactionOn" label="Date" type="date" required min={today} placeholder="Select date" />
                    </Show>
                    <Show when={isRecurringFrequency(frequency)}>
                      <FormTextField id="dtpEffectiveFrom" control={control} name="effectiveFrom" label="Effective From" type="date" required min={today} placeholder="Select effective from" />
                      <FormTextField id="dtpAuthorizedUntil" control={control} name="authorizedUntil" label="Authorized Until Date" type="date" required min={untilBounds.min} max={untilBounds.max} placeholder="Select authorized until date" />
                    </Show>
                    <Show when={frequency === FREQUENCY_IDS.monthly || frequency === FREQUENCY_IDS.annual}>
                      <FormSelect id="ddlChooseDate" control={control} name="dayOfMonth" label="Choose Date" required placeholder="Select choose date" options={[...DAY_OF_MONTH_OPTIONS]} clearable={false} />
                    </Show>
                  </FormGrid>
                  <Show when={frequency === FREQUENCY_IDS.weekly}>
                    <FormCheckboxGroup id="chkWeekDays" control={control} name="weekDays" legend="Post Payment On These Days" required inline options={[...WEEKDAY_OPTIONS]} />
                  </Show>
                </FormSection>
              </Show>
              <FormSection id="sectionPayAs" icon={<Icon as={UserRound} />} title="Pay As">
                <FormRadioGroup id="rdoPayAs" control={control} name="donorTypeId" legend="Pay As" inline options={payAsOptions(groups.length > 0)} />
                <FormGrid>
                  <Show when={donorTypeId === PAY_AS_IDS.group}>
                    <FormSelect id="ddlGroup" control={control} name="groupId" label="Group" required placeholder="Select group" options={groupOptions(groups)} clearable={false} />
                  </Show>
                  <Show when={isOrganization}>
                    <FormSelect id="ddlCategory" control={control} name="categoryId" label="Category" required placeholder="Select category" options={categoryOptions(data?.categories ?? [])} clearable={false} />
                  </Show>
                </FormGrid>
              </FormSection>
              <FormSection
                id="sectionPrayer"
                icon={<Icon as={Church} />}
                title="Prayer Intentions"
                footer={(
                  <FormActions variant="footer">
                    <Show when={access.canWrite}>
                      <Show
                        when={isEdit}
                        fallback={<Button id="btnPay" type="submit" variant="primary" startIcon={<Icon as={CreditCard} />} loading={isSubmitting} disabled={!canPay}>Pay</Button>}
                      >
                        <Button id="btnUpdateDonation" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting} disabled={!canPay || !isEditable}>Update</Button>
                      </Show>
                    </Show>
                    <Button id="btnCancelDonation" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
                  </FormActions>
                )}
              >
                <FormCheckbox id="chkPrayerIntention" control={control} name="hasPrayer" label="Add A Prayer Intention" />
                <Show when={hasPrayer}>
                  <FormGrid cols={1}>
                    <FormTextarea id="txtaPrayerIntention" control={control} name="prayerIntention" label="Prayer Intention" placeholder="Enter prayer intention" maxLength={GIVING_FIELD_LIMITS.prayerIntention} showCount />
                  </FormGrid>
                </Show>
              </FormSection>
              <Show when={hasPayment}>
                <DonationPaymentSection
                  control={control}
                  organizationId={header.organizationId}
                  isSchedule={chargedFrequency !== FREQUENCY_IDS.oneTime}
                  newLabel={newMethod ? newAccountLabel(newMethod) : undefined}
                  onChangeNew={() => { setNewMethod(null) }}
                  pageTitle={PAGE_TITLE}
                />
              </Show>
            </Grid>
          </Form>
        </>
      )}
      <PaymentMethodModal open={isAddingMethod} pageTitle={PAGE_TITLE} onSubmit={handleNewMethod} onClose={handleCloseNewMethod} />
      <PaymentResultModal outcome={outcome} closing={closing} onClose={() => { void handleCloseResult() }} />
      {survey && <DonationSurveyModal survey={survey} onClose={handleCloseSurvey} />}
    </Stack>
  )
  //#endregion
}

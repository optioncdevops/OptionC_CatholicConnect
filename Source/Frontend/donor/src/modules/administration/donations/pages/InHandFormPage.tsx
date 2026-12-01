import { useCallback, useEffect, useMemo, useState } from 'react'
import { Save, X, HandCoins, HandHeart, NotepadText, UserRound, Wallet } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormGrid, FormNativeSelect, FormPhoneField, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormTextField, FormTextarea,
} from '@app/components/form'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useCreateInHand, useInHandEventItems, useInHandFormData, useInHandGroupMembers } from '../hooks/useDonations'
import type { InHandEventItem, InHandFormValues } from '../types/Donation.types'
import {
  DONATION_FROM_OPTIONS, DONATION_PATHS, DONATION_TYPE_OPTIONS, DONOR_TYPE_OPTIONS, categoryOptions, donationForOptions, donorOptions, emptyInHand, eventOptions, groupOptions,
  toInHandInput, toLineFormValues,
} from '../utils/donationUtils'
import { DONATION_FIELD_LIMITS, DONATION_TYPE_IDS, DONOR_TYPE_IDS, inHandSchema } from '../validators/Donation.validator'
import { InKindGiftsTable } from './partials/InKindGiftsTable'

const PAGE_TITLE = 'In Hand Cash/Gift/Check'

/** No offered items: the gift is a free-text gift (or the form is not on an event gift). */
const NO_ITEMS: readonly InHandEventItem[] = Object.freeze([])

/**
 * In Hand Cash/Gift/Check (`/in-hand`, Admin; legacy `in-hands`): records a donation the Admin received. Donation From an existing donor
 * (individual, or a group and one of its joined members) or a new donor (names, e-mail, phone; an e-mail that already has an account records
 * the donation on it, the API's message says so); Donation For an event or the organisation (a category); Cash, Gift or Check. A gift on an
 * event with offered items is given per item (In Kind Gifts, sent by item id); any other gift has a gift type, a quantity and an estimate. A
 * check starts Submitted. Save shows the API's message and starts a new entry; Cancel clears the form.
 */
export default function InHandFormPage() {
  //#region Hooks
  const access = useFeatureAccess(DONATION_PATHS.inHand)
  const formData = useInHandFormData()
  const create = useCreateInHand()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const today = todayIsoDate()
  const events = formData.data?.events ?? []
  const hasEvents = events.length > 0
  //#endregion

  //#region Form
  const schema = useMemo(() => inHandSchema(today), [today])
  const { control, handleSubmit, reset, setValue, formState: { isSubmitting } } = useForm<InHandFormValues>({ resolver: zodResolver(schema), defaultValues: emptyInHand(true) })
  const { fields, replace } = useFieldArray({ control, name: 'lines', keyName: 'fieldKey' })
  const [donationFrom, donorTypeId, groupId, memberId, donationFor, eventId, donationTypeId] = useWatch({
    control,
    name: ['donationFrom', 'donorTypeId', 'groupId', 'memberId', 'donationFor', 'eventId', 'donationTypeId'],
  })
  const isExisting = donationFrom === 'existing'
  const isGroup = isExisting && donorTypeId === DONOR_TYPE_IDS.group
  const isEvent = donationFor === 'event'
  const isGift = donationTypeId === DONATION_TYPE_IDS.gift
  const isCheck = donationTypeId === DONATION_TYPE_IDS.check
  const members = useInHandGroupMembers(isGroup ? toPositiveInt(groupId) : undefined)
  const eventItems = useInHandEventItems(isGift && isEvent ? toPositiveInt(eventId) : undefined)
  const offered = isGift && isEvent ? eventItems.data ?? NO_ITEMS : NO_ITEMS
  const isInKind = isGift && isEvent && fields.length > 0
  //#endregion

  //#region Functions
  const clearMember = useCallback(() => { setValue('memberId', '') }, [setValue])
  const switchToOrganization = useCallback(() => { setValue('donationFor', 'organization') }, [setValue])
  //#endregion

  //#region Effects
  /** The In Kind Gifts rows follow the chosen event's offered items (none for cash, a check, an organisation gift or a free-text gift). */
  useEffect(() => { replace(toLineFormValues(offered)) }, [offered, replace])
  /** A member of another group no longer belongs to the chosen group. */
  useClearStaleValue(groupId === '' || (members.data !== undefined && !members.data.some((member) => idToText(member.userId) === memberId)), memberId !== '', clearMember)
  /** "Event" is not offered when the organisation has no fund-raising event (legacy). */
  useClearStaleValue(formData.data !== undefined && !hasEvents && isEvent, true, switchToOrganization)
  //#endregion

  //#region Handlers
  const handleValid = async (values: InHandFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await create.mutateAsync(toInHandInput(values)))
      reset(emptyInHand(hasEvents))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<InHandFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => {
    setFormError(undefined)
    reset(emptyInHand(hasEvents))
  }
  //#endregion

  //#region Render
  if (formData.isLoading) return <PageSpinner />
  if (formData.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(formData.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formInHand" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionDonation" icon={<Icon as={HandCoins} />} title="Donation">
          <Grid cols={3} gap={4}>
            <FormSection id="sectionDonationFrom" level="secondary" icon={<Icon as={UserRound} />} title="Donation From">
          <FormGrid cols={1}>
            <FormRadioGroup id="rdoDonationFrom" control={control} name="donationFrom" legend="Donation From" inline options={[...DONATION_FROM_OPTIONS]} />
            <Show
              when={isExisting}
              fallback={(
                <>
                  <FormTextField id="txtFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={DONATION_FIELD_LIMITS.firstName} />
                  <FormTextField id="txtLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={DONATION_FIELD_LIMITS.lastName} />
                  <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email" maxLength={DONATION_FIELD_LIMITS.email} />
                  <FormPhoneField id="txtPhoneNumber" control={control} name="phoneNumber" label="Phone Number" required placeholder="(###) ###-####" />
                </>
              )}
            >
              <FormNativeSelect id="ddlDonorType" control={control} name="donorTypeId" label="Donor Type" required autoFocus placeholder="Select donor type" options={[...DONOR_TYPE_OPTIONS]} />
              <Show
                when={isGroup}
                fallback={<FormSelect id="ddlDonorName" control={control} name="donorId" label="Donor Name" required clearable={false} placeholder="Select donor name" options={donorOptions(formData.data?.donors ?? [])} />}
              >
                <FormNativeSelect id="ddlGroupDonors" control={control} name="groupId" label="Group" required placeholder="Select group" options={groupOptions(formData.data?.groups ?? [])} />
                <FormSelect
                  id="ddlGroupMember"
                  control={control}
                  name="memberId"
                  label="Group Member"
                  clearable={false}
                  required
                  placeholder="Select group member"
                  loading={members.isFetching}
                  disabled={groupId === ''}
                  options={donorOptions(members.data ?? [])}
                />
              </Show>
            </Show>
          </FormGrid>
          <Show when={members.error}>
            <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(members.error)}</Alert>
          </Show>
        </FormSection>

        <FormSection id="sectionDonationFor" level="secondary" icon={<Icon as={HandHeart} />} title="Donation For">
          <FormGrid cols={1}>
            <FormNativeSelect id="ddlDonationFor" control={control} name="donationFor" label="Donation For" required placeholder="Select donation for" options={donationForOptions(hasEvents)} />
            <Show
              when={isEvent}
              fallback={<FormNativeSelect id="ddlCategory" control={control} name="categoryId" label="Category" required placeholder="Select category" options={categoryOptions(formData.data?.categories ?? [])} />}
            >
              <FormNativeSelect id="ddlEvent" control={control} name="eventId" label="Event" required placeholder="Select event" options={eventOptions(events)} />
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionDonationType" level="secondary" icon={<Icon as={Wallet} />} title="Donation Type">
          <FormGrid cols={1}>
            <FormRadioGroup id="rdoDonationType" control={control} name="donationTypeId" legend="Donation Type" inline options={[...DONATION_TYPE_OPTIONS]} />
            <Show when={isCheck}>
              <FormTextField id="txtCheckNumber" control={control} name="chequeNumber" label="Check Number" required inputFormat="digits" placeholder="Enter check number" maxLength={DONATION_FIELD_LIMITS.chequeNumber} />
              <FormTextField id="txtAccountNumber" control={control} name="accountNumber" label="Account Number" required inputFormat="digits" placeholder="Enter account number" maxLength={DONATION_FIELD_LIMITS.accountNumber} />
              <FormTextField id="dtpCheckDate" control={control} name="chequeDate" label="Check Date" type="date" required min={today} placeholder="Select check date" />
            </Show>
            <Show when={isGift && !isInKind && !eventItems.isFetching}>
              <FormTextField id="txtGiftType" control={control} name="giftType" label="Gift Type" required placeholder="Enter gift type" maxLength={DONATION_FIELD_LIMITS.giftType} />
              <FormTextField
                id="txtGiftQuantity"
                control={control}
                name="giftQuantity"
                label="Gift Quantity"
                inputFormat="integer"
                required
                placeholder="Enter gift quantity"
              />
            </Show>
            <Show when={!isInKind && !(isGift && eventItems.isFetching)}>
              <FormTextField
                id="txtAmount"
                control={control}
                name="amount"
                label={isGift ? 'Estimate Amount' : 'Amount'}
                inputFormat="money"
                startSymbol="$"
                required
                placeholder={isGift ? 'Enter estimate amount' : 'Enter amount'}
              />
            </Show>
          </FormGrid>
          <Show when={eventItems.error}>
            <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(eventItems.error)}</Alert>
          </Show>
        </FormSection>
          </Grid>
        </FormSection>

        <FormSection id="sectionDonationDetails" icon={<Icon as={NotepadText} />} title={isInKind ? 'Gifts And Description' : 'Description'}>
          <Show when={isInKind}>
            <InKindGiftsTable control={control} fields={fields} />
          </Show>
          <FormGrid cols={1}>
            <FormTextarea id="txtaDescription" control={control} name="description" label="Description" placeholder="Enter description" maxLength={DONATION_FIELD_LIMITS.description} showCount />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button id="btnSaveInHand" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id="btnCancelInHand" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

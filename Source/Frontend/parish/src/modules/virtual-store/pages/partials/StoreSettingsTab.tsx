import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { ALL_ROWS_PAGE_SIZE, DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveStoreSetting, useStoreSetting } from '../../hooks/useVirtualStore'
import type { StoreSettingFormValues } from '../../types/VirtualStore.types'
import { STORE_WEEKDAYS, emptyStoreSetting, toStoreSettingFormValues, toStoreSettingInput } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, storeSettingSchema } from '../../validators/VirtualStore.validator'
import { InfoTip } from './InfoTip'
import { StoreHourTimeField } from './StoreHourTimeField'

export interface StoreSettingsTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Settings feature (118); otherwise the form is read only. */
  canWrite: boolean
}

/** The seven weekdays by their position in the form (0 Monday to 6 Sunday), so each row has a typed field name. */
const DAY_ROWS: (0 | 1 | 2 | 3 | 4 | 5 | 6)[] = [0, 1, 2, 3, 4, 5, 6]

/**
 * The Store Settings tab (feature 118, the Admin by default): the store on or off, its name, about text, location and map link, the contact, the opening hours of the
 * seven weekdays and a note, a temporary notice with its days, whether prices and the exact quantity are shown to the members, the currency, and after how many
 * days an item that was not updated asks the member to confirm with the office. Turning the store off never deletes an item.
 */
export function StoreSettingsTab({ pageTitle, canWrite }: StoreSettingsTabProps) {
  //#region Hooks
  const setting = useStoreSetting(true)
  const save = useSaveStoreSetting()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (setting.data ? toStoreSettingFormValues(setting.data) : undefined), [setting.data])
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<StoreSettingFormValues>({ resolver: zodResolver(storeSettingSchema), defaultValues: emptyStoreSetting(), values })
  const showPrices = useWatch({ control, name: 'showPrices' })
  //#endregion

  //#region Handlers
  const onValid = async (v: StoreSettingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toStoreSettingInput(v)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreSettingFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const cancel = () => { setFormError(undefined); reset(values) }
  //#endregion

  //#region Columns
  const hourColumns = useMemo<ColumnDef<(typeof DAY_ROWS)[number]>[]>(() => [
    { id: 'day', header: 'Day', accessorFn: (day) => STORE_WEEKDAYS[day], enableSorting: false },
    { id: 'open', header: 'Open', enableSorting: false, cell: ({ row }) => <FormSwitch control={control} id={`chkStoreDayOpen${String(row.original + 1)}`} name={`hours.${row.original}.isOpen`} label="Open" /> },
    { id: 'opensAt', header: 'Opens At', enableSorting: false, cell: ({ row }) => <StoreHourTimeField control={control} day={row.original} kind="open" /> },
    { id: 'closesAt', header: 'Closes At', enableSorting: false, cell: ({ row }) => <StoreHourTimeField control={control} day={row.original} kind="close" /> },
  ], [control])
  //#endregion

  //#region Render
  if (setting.isLoading) return <PageSpinner />
  if (setting.error || !setting.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(setting.error)}</Alert>

  return (
    <Form id="formStoreSetting" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
      <FormRequiredNote id="txtStoreSettingRequiredNote" />
      <FormSection id="sectionStoreProfile" title="Store">
        <FormGrid cols={3}>
          <FormSpan>
            <Row gap={2}><FormSwitch control={control} id="chkStoreEnabled" name="isEnabled" label="Store Enabled" /><InfoTip text="When the store is off, the members do not see it. Your items are kept." /></Row>
          </FormSpan>
          <FormTextField control={control} id="txtStoreName" name="storeName" label="Store Name" required autoFocus placeholder="Enter store name" maxLength={STORE_FIELD_LIMITS.storeName} autoComplete="off" />
          <FormTextField control={control} id="txtStoreLocation" name="location" label="Location" placeholder="Enter location, for example Parish Office, Ground Floor" maxLength={STORE_FIELD_LIMITS.location} autoComplete="off" />
          <FormTextField control={control} id="txtStoreMapLink" name="mapLink" label="Map Link" placeholder="Enter map link, for example https://maps.example.com/parish" maxLength={STORE_FIELD_LIMITS.mapLink} autoComplete="off" />
          <FormSpan>
            <FormTextarea control={control} id="txtaStoreAbout" name="about" label="About The Store" placeholder="Enter about the store" rows={3} maxLength={STORE_FIELD_LIMITS.about} showCount />
          </FormSpan>
        </FormGrid>
      </FormSection>
      <FormSection id="sectionStoreContact" title="Contact" description="Leave these empty to show the parish office contact.">
        <FormGrid cols={3}>
          <FormTextField control={control} id="txtStoreContactPhone" name="contactPhone" label="Contact Phone" inputFormat="phone" placeholder="Enter contact phone" autoComplete="off" />
          <FormTextField control={control} id="txtStoreContactEmail" name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={STORE_FIELD_LIMITS.contactEmail} autoComplete="off" />
        </FormGrid>
      </FormSection>
      <Grid cols="2-1" gap={8}>
      <FormSection id="sectionStoreHours" title="Opening Hours">
        <DataTable id="tblStoreHours" level="secondary" columns={hourColumns} data={DAY_ROWS} getRowId={(day) => String(day)} searchable={false} columnMenu={false} hidePrint initialPageSize={ALL_ROWS_PAGE_SIZE} emptyTitle="No Days" />
        <FormGrid cols={3}>
          <FormSpan>
            <FormTextField control={control} id="txtStoreHoursNote" name="hoursNote" label="Hours Note" placeholder="Enter note, for example Closed On Holy Days" maxLength={STORE_FIELD_LIMITS.hoursNote} autoComplete="off" />
          </FormSpan>
        </FormGrid>
      </FormSection>
        <Stack gap={6}>
      <FormSection id="sectionStoreNotice" title="Temporary Notice" description="Shown as a banner on the member page, for example Store Closed 24 To 26 December.">
        <FormGrid cols={2}>
          <FormSpan>
            <FormTextField control={control} id="txtStoreNoticeText" name="noticeText" label="Notice" placeholder="Enter notice" maxLength={STORE_FIELD_LIMITS.noticeText} autoComplete="off" />
          </FormSpan>
          <FormTextField control={control} id="dtpStoreNoticeFrom" name="noticeFrom" label="Show From" type="date" placeholder="Select show from" />
          <FormTextField control={control} id="dtpStoreNoticeTo" name="noticeTo" label="Show Until" type="date" placeholder="Select show until" />
        </FormGrid>
      </FormSection>
      <FormSection id="sectionStoreDisplay" title="What Members See">
        <FormGrid cols={2}>
          <Row gap={2}><FormSwitch control={control} id="chkStoreShowQuantity" name="showQuantity" label="Show Quantity To Members" /><InfoTip text="When off, members see only Available, Low Stock or Out Of Stock." /></Row>
          <Row gap={2}><FormSwitch control={control} id="chkStoreShowPrices" name="showPrices" label="Show Prices" /><InfoTip text="Members see the price of each item in the shop. Staff always see and set prices, and an item needs a price to be sold or ordered." /></Row>
          <Show when={showPrices}>
            <FormTextField control={control} id="txtStoreCurrency" name="currency" label="Currency" required placeholder="Enter currency, for example USD" maxLength={STORE_FIELD_LIMITS.currencyLength} autoComplete="off" />
          </Show>
        </FormGrid>
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtStoreStaleAfterDays" name="staleAfterDays" label="Stale After (Days)" required placeholder="Enter days" inputFormat="digits" maxLength={STORE_FIELD_LIMITS.staleAfterDaysDigits} hint="An item not updated for this many days asks members to confirm availability with the office." autoComplete="off" />
          <FormTextField control={control} id="txtStoreDefaultLowStock" name="defaultLowStock" label="Default Low Stock Level" placeholder="Enter default low stock level" inputFormat="digits" maxLength={STORE_FIELD_LIMITS.quantityDigits} hint="Used for an item that has no Low Stock Level of its own. Leave empty for none." autoComplete="off" />
        </FormGrid>
      </FormSection>
        </Stack>
      </Grid>
      <Show when={canWrite}>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveStoreSetting" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelStoreSetting" variant="outline" onClick={cancel} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Show>
    </Form>
  )
  //#endregion
}

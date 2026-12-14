import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Save, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { ALL_ROWS_PAGE_SIZE, DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { PagePanel, Row, Show } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveStoreSetting, useStoreSetting } from '../../hooks/useVirtualStore'
import type { StoreSettingFormValues } from '../../types/VirtualStore.types'
import { STORE_PATHS, STORE_WEEKDAYS, emptyStoreSetting, toStoreSettingFormValues, toStoreSettingInput } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, storeSettingSchema } from '../../validators/VirtualStore.validator'
import { InfoTip } from './InfoTip'
import { OnlinePaymentSwitch } from './OnlinePaymentSwitch'
import { StoreHourTimeField } from './StoreHourTimeField'

export interface StoreSettingsTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Settings feature (118); otherwise the form is read only. */
  canWrite: boolean
  /** True with Read on the Store Online Payment feature (126): the Online Payment Enabled switch is shown. */
  canReadPayments: boolean
  /** True with Read/Write on the Store Online Payment feature (126): the Online Payment Enabled switch can be changed. */
  canWritePayments: boolean
}

/** The seven weekdays by their position in the form (0 Monday to 6 Sunday), so each row has a typed field name. */
const DAY_ROWS: (0 | 1 | 2 | 3 | 4 | 5 | 6)[] = [0, 1, 2, 3, 4, 5, 6]

/**
 * The Store Settings tab (feature 118, the Admin by default): the store on or off, its name, about text, location and map link, the contact, and the opening hours of the
 * seven weekdays with a note. The temporary notice, the member display options (quantity, prices, currency), the stale days and the default low stock level are not shown here:
 * a save sends back the values the store already has. Turning the store off never deletes an item.
 */
export function StoreSettingsTab({ pageTitle, canWrite, canReadPayments, canWritePayments }: StoreSettingsTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const setting = useStoreSetting(true)
  const save = useSaveStoreSetting()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (setting.data ? toStoreSettingFormValues(setting.data) : undefined), [setting.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<StoreSettingFormValues>({ resolver: zodResolver(storeSettingSchema), defaultValues: emptyStoreSetting(), values })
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

  /** Cancel leaves the page for the store dashboard; unsaved changes are asked about by the form's guard. */
  const cancel = () => { void navigate(STORE_PATHS.list) }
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
      <PagePanel>
        <FormGrid cols={3}>
          <FormSpan>
            <Row gap={8} wrap>
              <Row gap={2}><FormSwitch control={control} id="chkStoreEnabled" name="isEnabled" label="Store Enabled" /><InfoTip text="When the store is off, the members do not see it. Your items are kept." /></Row>
              <Show when={canReadPayments}>
                <OnlinePaymentSwitch pageTitle={pageTitle} canWrite={canWritePayments} />
              </Show>
            </Row>
          </FormSpan>
          <FormTextField control={control} id="txtStoreName" name="storeName" label="Store Name" required autoFocus placeholder="Enter store name" maxLength={STORE_FIELD_LIMITS.storeName} autoComplete="off" />
          <FormTextField control={control} id="txtStoreLocation" name="location" label="Location" placeholder="Enter location, for example Parish Office, Ground Floor" maxLength={STORE_FIELD_LIMITS.location} autoComplete="off" />
          <FormTextField control={control} id="txtStoreMapLink" name="mapLink" label="Map Link" placeholder="Enter map link, for example https://maps.example.com/parish" maxLength={STORE_FIELD_LIMITS.mapLink} autoComplete="off" />
          <FormTextField control={control} id="txtStoreContactPhone" name="contactPhone" label="Contact Phone" hint="Leave the contact empty to show the parish office contact." inputFormat="phone" placeholder="Enter contact phone" autoComplete="off" />
          <FormTextField control={control} id="txtStoreContactEmail" name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={STORE_FIELD_LIMITS.contactEmail} autoComplete="off" />
          <FormSpan>
            <FormTextarea control={control} id="txtaStoreAbout" name="about" label="About The Store" placeholder="Enter about the store" rows={3} maxLength={STORE_FIELD_LIMITS.about} showCount />
          </FormSpan>
        </FormGrid>
      </PagePanel>
      <FormSection id="sectionStoreHours" title="Opening Hours">
        <DataTable id="tblStoreHours" level="secondary" columns={hourColumns} data={DAY_ROWS} getRowId={(day) => String(day)} searchable={false} columnMenu={false} hidePrint initialPageSize={ALL_ROWS_PAGE_SIZE} emptyTitle="No Days" />
      </FormSection>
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

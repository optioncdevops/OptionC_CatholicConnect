import { useMemo, useState } from 'react'
import { DollarSign, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { FileUpload, Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormTextField, TextField } from '@app/components/form'
import { Grid, Show, Text } from '@app/components/layout'
import { Avatar, Button, ConfirmDialog, Icon, IconButton } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { SponsorLogoTile } from '../../components/SponsorLogo'
import { useCreateSponsor, useDeleteSponsorLogo, useInKindItemOptions, useSponsorList, useSponsorshipTypes, useUpdateSponsor, useUploadSponsorLogo } from '../../hooks/useSponsors'
import type { Sponsor, SponsorFormState, SponsorFormValues } from '../../types/Sponsor.types'
import type { InKindItem } from '@modules/event-operations/in-kind-gifts'
import { DONATION_TYPES, emptySponsor, sponsorListPath, toFormValues, toInput, toSponsorshipTypeOptions } from '../../utils/sponsorUtils'
import { SPONSOR_CODES, SPONSOR_FIELD_LIMITS, SPONSOR_FILE_LIMITS, sponsorSchema, validateSponsorLogo } from '../../validators/Sponsor.validator'

export interface SponsorFormProps {
  eventId: number
  /** The sponsor to edit; undefined for an add. */
  sponsor?: Sponsor
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only, no Save and no logo change. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The sponsor form, one for an add and an edit: the name, the type of sponsorship, the type of donation with the amount (Amount) or the item
 * name and count (In Kind Gifts), and the logo (PNG or JPEG, at most 1 MB). The sponsor is saved first and the chosen logo uploaded with its id;
 * a saved sponsor returns to the list. The API checks every rule again.
 */
export function SponsorForm({ eventId, sponsor, canChange, pageTitle }: SponsorFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateSponsor()
  const update = useUpdateSponsor()
  const uploadLogo = useUploadSponsorLogo()
  const removeLogo = useDeleteSponsorLogo()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemoveLogo, setConfirmRemoveLogo] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<SponsorFormValues>({
    resolver: zodResolver(sponsorSchema),
    defaultValues: sponsor ? toFormValues(sponsor) : emptySponsor(),
  })
  const [donationType, itemName, itemCount] = useWatch({ control, name: ['donationType', 'itemName', 'itemCount'] })
  //#endregion

  //#region Functions
  const isAmount = donationType === SPONSOR_CODES.amount
  const types = useSponsorshipTypes(eventId)
  const typeOptions = useMemo(() => toSponsorshipTypeOptions(types.data, sponsor), [types.data, sponsor])
  // The In Kind Gifts item is chosen from the items of the event (with their counts); when the list cannot be read or is empty the item name stays a typed field.
  const inKind = useInKindItemOptions(eventId, !isAmount)
  // What the other sponsors of the event already give of each item counts as received: the first page of 100 sponsors is read (an event has far fewer), and this sponsor's own gift is left out.
  const sponsorsOfEvent = useSponsorList({ eventId, pageNumber: 1, pageSize: 100 })
  const givenBySponsors = useMemo(() => {
    const given = new Map<string, number>()
    for (const other of sponsorsOfEvent.data?.items ?? []) {
      if (other.id === sponsor?.id || other.itemName === null || other.itemCount === null) continue
      given.set(other.itemName, (given.get(other.itemName) ?? 0) + other.itemCount)
    }
    return given
  }, [sponsorsOfEvent.data, sponsor?.id])
  const inKindItems = useMemo(() => (inKind.data ?? []).filter((item) => item.isActive || item.name === sponsor?.itemName), [inKind.data, sponsor?.itemName])
  const useItemList = !isAmount && inKindItems.length > 0
  // One row per in-kind item of the event: the counts of the item and a quantity box. Typing a quantity in a row chooses that item (a sponsor gives one item), so the other rows go empty.
  const itemColumns: ColumnDef<InKindItem>[] = [
    { id: 'name', header: 'Item Name', accessorFn: (row) => row.name, enableSorting: false },
    { id: 'required', header: 'Required Items', accessorFn: (row) => (row.requiredQuantity > 0 ? String(row.requiredQuantity) : '-'), enableSorting: false },
    { id: 'received', header: 'Received Items', accessorFn: (row) => String(row.receivedQuantity + (givenBySponsors.get(row.name) ?? 0)), enableSorting: false },
    { id: 'pending', header: 'Pending Items', accessorFn: (row) => (row.requiredQuantity > 0 ? String(Math.max(row.requiredQuantity - row.receivedQuantity - (givenBySponsors.get(row.name) ?? 0), 0)) : '-'), enableSorting: false },
    {
      id: 'quantity',
      header: 'Quantity',
      enableSorting: false,
      cell: ({ row }) => {
        const pending = Math.max(row.original.requiredQuantity - row.original.receivedQuantity - (givenBySponsors.get(row.original.name) ?? 0), 0)
        const hasTarget = row.original.requiredQuantity > 0
        // An item with nothing pending takes no new quantity (unless this sponsor already holds it, so the box can still be cleared).
        const full = hasTarget && pending === 0 && itemName !== row.original.name
        return (
        <TextField
          id={`txtSponsorItemQuantity${String(row.original.id)}`}
          label="Quantity"
          hideLabel
          type="number"
          startIcon={null}
          placeholder="Enter quantity"
          min={SPONSOR_FIELD_LIMITS.itemCountMin}
          max={hasTarget ? Math.max(pending, SPONSOR_FIELD_LIMITS.itemCountMin) : SPONSOR_FIELD_LIMITS.itemCountMax}
          disabled={!canChange || full}
          step={SPONSOR_FIELD_LIMITS.itemCountStep}
          value={itemName === row.original.name && itemCount !== undefined ? String(itemCount) : ''}
          onChange={(e) => {
            const text = e.target.value
            setValue('itemName', text === '' ? '' : row.original.name, { shouldDirty: true, shouldValidate: true })
            setValue('itemCount', text === '' ? undefined : (hasTarget ? Math.min(Number(text), Math.max(pending, SPONSOR_FIELD_LIMITS.itemCountMin)) : Number(text)), { shouldDirty: true, shouldValidate: true })
          }}
        />
        )
      },
    },
  ]
  const donationOptions = useMemo(() => DONATION_TYPES.map((option) => ({ ...option, disabled: !canChange })), [canChange])
  const chosenLogoUrl = useObjectUrl(files[0])
  const goToList = () => { void navigate(sponsorListPath(eventId)) }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Handlers
  const onValid = async (values: SponsorFormValues) => {
    setFormError(undefined)
    const file = files[0]
    const fileProblem = file ? validateSponsorLogo(file) : undefined
    if (fileProblem) {
      notify.warning(pageTitle, fileProblem)
      return
    }
    let id = sponsor?.id
    try {
      if (sponsor) {
        notify.result(pageTitle, await update.mutateAsync({ eventId, id: sponsor.id, input: toInput(values) }))
      } else {
        const result = await create.mutateAsync({ eventId, input: toInput(values) })
        notify.result(pageTitle, result)
        id = result.data
      }
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    if (file && id !== undefined) {
      try {
        notify.result(pageTitle, await uploadLogo.mutateAsync({ eventId, id, file }))
      } catch (e) {
        notify.failure(pageTitle, e)
        const editState: SponsorFormState = { eventId, id }
        if (!sponsor) void navigate('/edit-sponsor', { replace: true, state: editState })
        return
      }
    }
    goToList()
  }

  const onInvalid = (errors: FieldErrors<SponsorFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const confirmLogoRemoval = () => {
    if (!sponsor) return
    removeLogo.mutate({ eventId, id: sponsor.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemoveLogo(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemoveLogo(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSponsor" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtSponsorRequiredNote" />
      <FormSection id="sectionSponsor" title="Sponsor">
        <FormGrid>
          <FormTextField control={control} id="txtSponsorName" name="name" label="Sponsor Name" required autoFocus placeholder="Enter sponsor name" maxLength={SPONSOR_FIELD_LIMITS.name} disabled={!canChange} autoComplete="off" />
          <FormSelect control={control} id="ddlSponsorshipType" name="sponsorshipType" label="Type Of Sponsorship" required clearable={false} searchable={false} placeholder="Select type of sponsorship" options={typeOptions} loading={types.isFetching} disabled={!canChange} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionSponsorDonation" title="Donation">
        <FormGrid>
          <FormRadioGroup control={control} id="rdoDonationType" name="donationType" legend="Type Of Donation" required inline options={donationOptions} />
          <Show when={isAmount}>
            <FormTextField
              control={control}
              id="txtSponsorAmount"
              name="amount"
              label="Donation Amount"
              type="number"
              required
              placeholder="Enter donation amount"
              startIcon={<Icon as={DollarSign} />}
              min={SPONSOR_FIELD_LIMITS.amountMin}
              max={SPONSOR_FIELD_LIMITS.amountMax}
              step={SPONSOR_FIELD_LIMITS.amountStep}
              disabled={!canChange}
            />
          </Show>
        </FormGrid>
        <Show when={!isAmount}>
          <Show when={useItemList}>
            <DataTable
              id="tblSponsorInKindItems"
              columns={itemColumns}
              data={inKindItems}
              getRowId={(row) => String(row.id)}
              searchable={false}
              columnMenu={false}
              embedded
              exportFileName="in-kind-items"
              emptyTitle="No In Kind Gift Items"
            />
            <Text id="txtSponsorInKindHint" size="sm" tone="muted">Enter the quantity in the row of the item the sponsor gives. A sponsor gives one item.</Text>
          </Show>
          <Show when={!useItemList}>
            <FormGrid>
              <FormTextField control={control} id="txtSponsorItemName" name="itemName" label="Item Name" required placeholder="Enter item name" maxLength={SPONSOR_FIELD_LIMITS.itemName} disabled={!canChange} autoComplete="off" />
              <FormTextField
                control={control}
                id="txtSponsorItemCount"
                name="itemCount"
                label="Item Count"
                type="number"
                required
                placeholder="Enter item count"
                min={SPONSOR_FIELD_LIMITS.itemCountMin}
                max={SPONSOR_FIELD_LIMITS.itemCountMax}
                step={SPONSOR_FIELD_LIMITS.itemCountStep}
                disabled={!canChange}
              />
            </FormGrid>
          </Show>
        </Show>
      </FormSection>

      <FormSection id="sectionSponsorLogo" title="Logo">
        {sponsor?.logoFileName ? (
          <Grid cols={3}>
            <SponsorLogoTile
              eventId={eventId}
              sponsor={sponsor}
              actions={canChange && sponsor.logoFileName ? <IconButton id="btnRemoveSponsorLogo" label="Remove Logo" tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setConfirmRemoveLogo(true) }} /> : undefined}
            />
          </Grid>
        ) : null}
        <Show when={!canChange && !sponsor?.logoFileName}>
          <Text id="txtNoSponsorLogo" tone="muted">No Logo Yet.</Text>
        </Show>
        <Show when={canChange}>
          <FileUpload
            id="fileSponsorLogo"
            label={sponsor?.logoFileName ? 'Replace Logo' : 'Upload Logo'}
            value={files}
            onChange={setFiles}
            preview={chosenLogoUrl ? <Avatar name="Chosen Logo" src={chosenLogoUrl} size="lg" /> : undefined}
            extensions={SPONSOR_FILE_LIMITS.extensions}
            maxSizeMb={SPONSOR_FILE_LIMITS.logoMaxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
        </Show>
      </FormSection>

      <FormActions>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveSponsor" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelSponsor" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardSponsor" {...guard.dialogProps} />
      <ConfirmDialog
        id="dlgRemoveSponsorLogo"
        open={confirmRemoveLogo}
        title="Remove Logo"
        message="Are you sure to remove the Logo of this sponsor? This cannot be undone."
        confirmLabel="Remove"
        tone="danger"
        loading={removeLogo.isPending}
        onConfirm={confirmLogoRemoval}
        onCancel={() => { setConfirmRemoveLogo(false) }}
      />
    </Form>
  )
  //#endregion
}

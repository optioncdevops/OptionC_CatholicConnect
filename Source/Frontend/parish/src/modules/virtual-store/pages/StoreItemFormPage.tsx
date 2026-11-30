import { useMemo, useState } from 'react'
import { ClipboardList, Megaphone, Save, Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileDropzone, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddStoreItemImage, useCatalogBanner, useSaveStoreItem, useStoreItem, useStoreItemAnnouncement, useStoreItemOptions, useUpdateStoreItemStatus } from '../hooks/useVirtualStore'
import type { StoreItemFormValues } from '../types/VirtualStore.types'
import { STORE_INVENTORY_PATHS } from '../utils/storeInventoryUtils'
import { STORE_PATHS, announcementState, emptyStoreItem, lookupOptions, storeIdFromState, toStoreItemFormValues, toStoreItemInput } from '../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, STORE_FILE_LIMITS, STORE_OPERATION, STORE_PUBLISH_STATUS, storeItemSchema } from '../validators/VirtualStore.validator'
import { StoreItemHistoryCard } from './partials/StoreItemHistoryCard'
import { StoreItemPhotosCard } from './partials/StoreItemPhotosCard'
import { InfoTip } from './partials/InfoTip'

const PAGE_TITLE = 'Item Details'

/**
 * Add (`/add-store-item`) and edit (`/edit-store-item`, the id in `location.state`) an item of the Virtual Store: the category, name, code, descriptions, quantity with its
 * unit and low stock level, the price when the store shows prices, Featured and New Until, and the notes for the office (staff only). An add can send photos with the
 * save; an edit keeps its photos and its History beneath the form. Save keeps the item as it is; Save And Publish also shows it to the members. A second person's change
 * made after the form was read is refused by the API (409) and shown in the form. An archived item is restored from the list before it can be changed.
 */
export default function StoreItemFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-store-item'
  const id = isEdit ? storeIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={STORE_PATHS.list} replace />
  return <StoreItemForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/** The form of one item; keyed by the item, so another item starts fresh. */
function StoreItemForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(STORE_PATHS.list)
  const inventoryAccess = useFeatureAccess(STORE_INVENTORY_PATHS.rights)
  const options = useStoreItemOptions()
  const banner = useCatalogBanner()
  const existing = useStoreItem(id)
  const save = useSaveStoreItem()
  const addPhoto = useAddStoreItemImage()
  const status = useUpdateStoreItemStatus()
  const announce = useStoreItemAnnouncement()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const isEdit = id !== undefined
  const schema = useMemo(() => storeItemSchema(isEdit ? 0 : STORE_FILE_LIMITS.maxImages), [isEdit])
  const values = useMemo(() => (existing.data ? toStoreItemFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<StoreItemFormValues>({ resolver: zodResolver(schema), defaultValues: emptyStoreItem(), values })
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const units = useMemo(() => lookupOptions(options.data?.units ?? []), [options.data])
  const currency = banner.data?.currency ?? undefined
  const archived = existing.data?.publishStatus === STORE_PUBLISH_STATUS.archived
  const published = existing.data?.publishStatus === STORE_PUBLISH_STATUS.published
  const canWrite = access.canWrite && !archived
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(STORE_PATHS.list) }
  //#endregion

  //#region Handlers
  const saveItem = async (v: StoreItemFormValues, publish: boolean) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync(toStoreItemInput(v, id, existing.data?.rowVersion, publish))
      notify.result(PAGE_TITLE, result)
      const itemId = id ?? result.data
      if (id === undefined && typeof itemId === 'number') {
        for (const file of v.photos) {
          try {
            notify.result(PAGE_TITLE, await addPhoto.mutateAsync({ itemId, file }))
          } catch (e) {
            notify.failure(PAGE_TITLE, e)
            void navigate('/edit-store-item', { state: { id: itemId }, replace: true })
            return
          }
        }
      }
      if (id !== undefined && publish && !published) notify.result(PAGE_TITLE, await status.mutateAsync({ ids: [id], operation: STORE_OPERATION.publish }))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const invalid = (errors: FieldErrors<StoreItemFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const openAnnouncement = () => {
    if (id === undefined) return
    announce.mutate(id, {
      onSuccess: (result) => { void navigate(STORE_PATHS.announcement, { state: announcementState(result.data.title, result.data.text) }) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  if (options.isLoading || (isEdit && existing.isLoading)) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (isEdit && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={published && access.canWrite}>
            <Button id="btnAnnounceStoreItem" variant="outline" startIcon={<Icon as={Megaphone} />} loading={announce.isPending} onClick={openAnnouncement}>Announce</Button>
          </Show>
        }
      />
      <Show when={archived}>
        <Alert tone="info" title={PAGE_TITLE}>This item is archived. Restore it from the Items list to change it.</Alert>
      </Show>
      <Form id="formStoreItem" onSubmit={(e) => { void handleSubmit((v) => saveItem(v, false), invalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtStoreItemRequiredNote" />
        <FormSection id="sectionStoreItem" title="Item">
          <FormGrid cols={3}>
            <FormSelect control={control} id="ddlStoreItemCategory" name="categoryId" label="Category" required placeholder="Select category" options={categories} />
            <FormTextField control={control} id="txtStoreItemName" name="name" label="Item Name" required autoFocus placeholder="Enter item name" maxLength={STORE_FIELD_LIMITS.itemName} autoComplete="off" />
            <FormTextField control={control} id="txtStoreItemCode" name="code" label="Item Code" placeholder="Enter item code" maxLength={STORE_FIELD_LIMITS.itemCode} autoComplete="off" />
            <FormTextField control={control} id="txtStoreItemShortDescription" name="shortDescription" label="Short Description" placeholder="Enter short description" maxLength={STORE_FIELD_LIMITS.shortDescription} autoComplete="off" />
            <FormSpan>
              <FormTextarea control={control} id="txtaStoreItemFullDescription" name="fullDescription" label="Full Description" placeholder="Enter full description" rows={4} maxLength={STORE_FIELD_LIMITS.fullDescription} showCount />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionStoreItemStock" title="Quantity" description={isEdit ? 'The quantity is the sum of the stock movements. Use Adjust Stock to correct it.' : undefined}>
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtStoreItemQuantity" name="quantity" label={isEdit ? 'Quantity Available' : 'Opening Stock'} required={!isEdit} disabled={isEdit} placeholder="Enter opening stock" inputFormat="digits" maxLength={STORE_FIELD_LIMITS.quantityDigits} hint={isEdit ? 'Changed only by Stock In, Stock Out and Adjustments.' : 'The stock the store starts with. Later changes are made on the Inventory tab.'} autoComplete="off" />
            <FormSelect control={control} id="ddlStoreItemUnit" name="unitId" label="Unit" placeholder="Select unit" options={units} />
            <FormTextField control={control} id="txtStoreItemLowStockLevel" name="lowStockLevel" label="Low Stock Level" placeholder="Enter low stock level" inputFormat="digits" maxLength={STORE_FIELD_LIMITS.quantityDigits} hint="At or below this number the status is Low Stock. Leave it empty and the item never shows Low Stock." autoComplete="off" />
          </FormGrid>
          <Show when={isEdit && inventoryAccess.canWrite}>
            <Button id="btnAdjustStoreItemStock" variant="outline" startIcon={<Icon as={ClipboardList} />} onClick={() => { void navigate(STORE_PATHS.list, { state: { tab: 'inventory', inventoryTab: 'adjustments', itemId: id } }) }}>Adjust Stock</Button>
          </Show>
        </FormSection>
        <FormSection key="price" id="sectionStoreItemPrice" title="Price" description="The selling price. Members see it only when Show Prices is on in Store Settings. An item without a price cannot be sold at the counter or ordered.">
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtStoreItemPrice" name="price" label="Price" placeholder="Enter price" startSymbol={currency} hint="An amount with two decimals at most, for example 12.50." autoComplete="off" />
            <FormTextField control={control} id="txtStoreItemPriceNote" name="priceNote" label="Price Note" placeholder="Enter price note, for example Per Box" maxLength={STORE_FIELD_LIMITS.priceNote} autoComplete="off" />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionStoreItemDisplay" title="Display">
          <FormGrid cols={3}>
            <Row gap={2}><FormSwitch control={control} id="chkStoreItemFeatured" name="isFeatured" label="Featured" /><InfoTip text="Featured items are shown first, in the Featured row." /></Row>
            <FormTextField control={control} id="dtpStoreItemNewUntil" name="newUntil" label="New Until" type="date" placeholder="Select new until" hint="The New tag shows until this date." />
            <FormSpan>
              <FormTextarea control={control} id="txtaStoreItemNotes" name="notesForOffice" label="Notes For Office" placeholder="Enter notes for the office" rows={3} maxLength={STORE_FIELD_LIMITS.notesForOffice} showCount />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <Show when={!isEdit && canWrite}>
          <FormSection key="photos" id="sectionStoreItemPhotos" title="Photos">
            <FormFileDropzone
              control={control}
              id="fileStoreItemNewPhotos"
              name="photos"
              label="Add Photos"
              multiple
              hint={`Up to ${String(STORE_FILE_LIMITS.maxImages)} JPEG or PNG photos. The first one is the main photo.`}
              extensions={STORE_FILE_LIMITS.extensions}
              maxSizeMb={STORE_FILE_LIMITS.maxSizeMb}
              onReject={(message) => { notify.warning(PAGE_TITLE, message) }}
            />
          </FormSection>
        </Show>
        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveStoreItem" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Show when={canWrite && !published}>
            <Button startIcon={<Icon as={Send} />} id="btnSaveAndPublishStoreItem" variant="outline" loading={isSubmitting} onClick={() => { void handleSubmit((v) => saveItem(v, true), invalid)() }}>Save And Publish</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelStoreItem" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={isEdit}>
        <StoreItemPhotosCard itemId={id ?? 0} images={existing.data?.images ?? []} canWrite={canWrite} pageTitle={PAGE_TITLE} />
        <StoreItemHistoryCard itemId={id ?? 0} pageTitle={PAGE_TITLE} />
      </Show>
    </Stack>
  )
  //#endregion
}

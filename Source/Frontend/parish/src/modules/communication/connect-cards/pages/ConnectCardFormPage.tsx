import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormFileDropzone, FormGrid, FormMultiSelect, FormRequiredNote, FormRichTextEditor, FormSection, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useConnectCard, useConnectCardOptions, useSaveConnectCard } from '../hooks/useConnectCards'
import type { ConnectCardFormValues } from '../types/ConnectCard.types'
import { connectCardIdFromState, emptyConnectCard, fieldsOfType, lookupOptions, toConnectCardFormValues, toConnectCardInput } from '../utils/connectCardUtils'
import { CONNECT_CARD_FIELD_LIMITS, CONNECT_CARD_FILE_LIMITS, CONNECT_CARD_TYPE, connectCardSchema } from '../validators/ConnectCard.validator'
import { GalleryImagesCard } from './partials/GalleryImagesCard'

const PAGE_TITLE = 'Connect Card Details'

/**
 * Add (`/add-connect-card`) and edit (`/edit-connect-card`, the id in `location.state`) a connect card (legacy `AddConnectCard`): the type (fixed once saved),
 * the name, Show To (roles), Date From and Date To, and the fields of the type (a link for a Link Card, content for a Page or Quote Card, a footer for a Quote
 * Card, a background image for every type but the Quote Card, gallery images for a Gallery Card once saved). Only the author or the Pastor edits (the API refuses others).
 */
export default function ConnectCardFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-connect-card'
  const id = isEdit ? connectCardIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to="/connect-cards" replace />
  return <ConnectCardForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/** The form of one card; keyed by the card, so another card starts fresh. */
function ConnectCardForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/connect-cards')
  const options = useConnectCardOptions()
  const existing = useConnectCard(id)
  const save = useSaveConnectCard()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const hasBackground = existing.data?.hasBackground === true
  const schema = useMemo(() => connectCardSchema(hasBackground), [hasBackground])
  const values = useMemo(() => (existing.data ? toConnectCardFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ConnectCardFormValues>({ resolver: zodResolver(schema), defaultValues: emptyConnectCard(), values })
  const typeId = useWatch({ control, name: 'typeId' })
  const used = fieldsOfType(typeId)
  const types = useMemo(() => lookupOptions(options.data?.types ?? []), [options.data])
  const roles = useMemo(() => lookupOptions(options.data?.roles ?? []), [options.data])
  const canWrite = access.canWrite && (id === undefined || existing.data?.canEdit === true)
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/connect-cards') }
  //#endregion

  //#region Handlers
  const handleValid = async (v: ConnectCardFormValues) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync(toConnectCardInput(id, v))
      notify.result(PAGE_TITLE, result)
      if (id === undefined && v.typeId === CONNECT_CARD_TYPE.gallery && typeof result.data === 'number') void navigate('/edit-connect-card', { state: { id: result.data }, replace: true })
      else goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ConnectCardFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  const hasGallery = id !== undefined && existing.data?.typeId === 8

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={id !== undefined && !canWrite}>
        <Alert tone="info" title={PAGE_TITLE}>Only the author or the pastor can change this card.</Alert>
      </Show>
      <Form id="formConnectCard" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionConnectCard" title="Card">
          <Grid cols={3}>
            <FormSelect control={control} id="ddlCardType" name="typeId" label="Card Type" required placeholder="Select card type" options={types} disabled={id !== undefined || !canWrite} />
            <FormTextField control={control} id="txtCardName" name="name" label="Card Name" required autoFocus placeholder="Enter card name" maxLength={CONNECT_CARD_FIELD_LIMITS.name} disabled={!canWrite} />
            <FormMultiSelect control={control} id="ddlShowTo" name="roleIds" label="Show To" required placeholder="Select show to" options={roles} disabled={!canWrite} />
          </Grid>
          <Grid cols={3}>
            <FormTextField control={control} id="dtpCardDateFrom" name="dateFrom" label="Date From" type="date" required placeholder="Select date from" disabled={!canWrite} />
            <FormTextField control={control} id="dtpCardDateTo" name="dateTo" label="Date To" type="date" required placeholder="Select date to" disabled={!canWrite} />
          </Grid>
          <FormGrid cols={3}>
            <Show when={used.link}>
              <FormSpan>
                <FormTextField control={control} id="txtCardLink" name="link" label="Link" required placeholder="Enter link" maxLength={CONNECT_CARD_FIELD_LIMITS.link} disabled={!canWrite} />
              </FormSpan>
            </Show>
            <Show when={used.content}>
              <FormSpan>
                <FormRichTextEditor control={control} id="txtaCardContent" name="content" label="Content" required placeholder="Enter content" minHeight={200} disabled={!canWrite} />
              </FormSpan>
            </Show>
            <Show when={used.footer}>
              <FormTextField control={control} id="txtCardFooter" name="footer" label="Footer" placeholder="Enter footer" maxLength={CONNECT_CARD_FIELD_LIMITS.footer} disabled={!canWrite} />
            </Show>
            <Show when={used.background && canWrite}>
              <FormSpan>
                <FormFileDropzone
                  control={control}
                  id="fileCardBackground"
                  name="background"
                  label="Background Image"
                  required={typeId !== CONNECT_CARD_TYPE.quote && !hasBackground}
                  hint={hasBackground ? `Current image: ${existing.data?.backgroundOriginalName ?? '-'}. Choose an image only to replace it.` : 'A JPEG or PNG image.'}
                  extensions={CONNECT_CARD_FILE_LIMITS.extensions}
                  maxSizeMb={CONNECT_CARD_FILE_LIMITS.maxSizeMb}
                  onReject={(message) => { notify.warning(PAGE_TITLE, message) }}
                />
              </FormSpan>
            </Show>
            <Show when={canWrite && hasBackground && typeId === CONNECT_CARD_TYPE.quote}>
              <FormCheckbox control={control} id="chkRemoveBackground" name="removeBackground" label="Remove Background Image" />
            </Show>
          </FormGrid>
        </FormSection>
        <FormActions variant={hasGallery ? 'inline' : 'bar'}>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveConnectCard" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelConnectCard" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={hasGallery}>
        <GalleryImagesCard cardId={id ?? 0} images={existing.data?.images ?? []} canWrite={canWrite} pageTitle={PAGE_TITLE} />
      </Show>
    </Stack>
  )
  //#endregion
}
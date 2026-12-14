import { useMemo, useState } from 'react'
import { ListChecks, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import {
  Form, FormActions, FormCheckbox, FormFileDropzone, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea,
} from '@app/components/formControls'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDocumentLibraryOptions, useDocumentPortalPages, useLibraryDocument, useSaveDocument } from '../hooks/useDocumentLibrary'
import type { DocumentFormValues } from '../types/DocumentLibrary.types'
import {
  LINK_TYPE_OPTIONS, documentIdFromState, emptyDocument, fieldsOfAccessMode, isPublishedStatusText, lookupOptions, portalPageOptions, toDocumentFormValues, toDocumentInput,
} from '../utils/documentLibraryUtils'
import {
  DOCUMENT_ACCESS_MODE, DOCUMENT_AUDIENCE, DOCUMENT_FIELD_LIMITS, DOCUMENT_FILE_LIMITS, DOCUMENT_LINK_TYPE, documentFileExtensions, documentSchema,
} from '../validators/DocumentLibrary.validator'
import { DocumentAudienceFamilies } from './partials/DocumentAudienceFamilies'
import { DocumentFilesTable } from './partials/DocumentFilesTable'

const PAGE_TITLE = 'Document Details'

/**
 * Add (`/add-library-document`) and edit (`/edit-library-document`, the id in `location.state`) a document of the Document Library: the category, title, description
 * and access mode; then a file with its language (View Only: PDF, JPG or PNG; View And Download: also Word and Excel) or a link (Link: a portal page chosen from the
 * list or an https web address); keywords, tag (with the due date reminder), featured, publish and expiry days, the details parishioners see, and the status on an
 * add (with Notify Parishioners when it is Published). On an edit the stored files are listed per language (Preview, Remove), and a file
 * chosen with a language adds that language's file or replaces it when the form is saved. Phase DC3: the audience (All Parishioners, or Selected Families chosen
 * in a picker), Pre-Fill With The Parishioner's Details for a PDF of a View Only or View And Download document (Map Fields on each stored PDF once it is saved),
 * and the Online Form access mode (no file or link: its fields are built on Form Fields, `/document-form-builder`, which a new form opens after its first save).
 */
export default function DocumentFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === '/edit-library-document'
  const id = isEdit ? documentIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to="/document-library" replace />
  return <DocumentForm key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/** The form of one document; keyed by the document, so another document starts fresh. */
function DocumentForm({ id }: { id: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/document-library')
  const options = useDocumentLibraryOptions()
  const existing = useLibraryDocument(id)
  const save = useSaveDocument()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const isNew = id === undefined
  const files = useMemo(() => existing.data?.files ?? [], [existing.data])
  const schema = useMemo(() => documentSchema(isNew, files.length > 0), [isNew, files.length])
  const values = useMemo(() => (existing.data ? toDocumentFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<DocumentFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyDocument(),
    values,
    resetOptions: { keepDirtyValues: true },
  })
  const accessMode = useWatch({ control, name: 'accessMode' })
  const linkType = useWatch({ control, name: 'linkType' })
  const status = useWatch({ control, name: 'status' })
  const audience = useWatch({ control, name: 'audience' })
  const isPersonalised = useWatch({ control, name: 'isPersonalised' })
  const used = fieldsOfAccessMode(accessMode)
  const portalPages = useDocumentPortalPages(used.link)
  const portalPageChoices = useMemo(() => portalPageOptions(portalPages.data ?? []), [portalPages.data])
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  const languages = useMemo(() => lookupOptions(options.data?.languages ?? []), [options.data])
  const accessModes = useMemo(() => lookupOptions(options.data?.accessModes ?? []), [options.data])
  const statuses = useMemo(() => lookupOptions(options.data?.statuses ?? []), [options.data])
  const audiences = useMemo(() => lookupOptions(options.data?.audiences ?? []), [options.data])
  const canWrite = access.canWrite
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/document-library') }
  const goToFormFields = (documentId: number) => { void navigate('/document-form-builder', { state: { id: documentId } }) }
  //#endregion

  //#region Handlers
  const handleValid = async (v: DocumentFormValues) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync(toDocumentInput(id, v))
      notify.result(PAGE_TITLE, result)
      if (isNew && used.form && typeof result.data === 'number' && result.data > 0) goToFormFields(result.data)
      else goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<DocumentFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  const hasFiles = files.length > 0
  const fileHint = accessMode === DOCUMENT_ACCESS_MODE.viewOnly
    ? 'A PDF, JPG or PNG file of at most 10 MB.'
    : 'A PDF, Word, Excel, JPG or PNG file of at most 10 MB.'
  const savedPersonalised = existing.data?.isPersonalised ?? false

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formDocument" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionDocumentDetails" title="Details">
          <FormGrid cols={3}>
            <FormSelect control={control} id="ddlDocumentCategory" name="categoryId" label="Category" required placeholder="Select category" options={categories} disabled={!canWrite} />
            <FormTextField control={control} id="txtDocumentTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={DOCUMENT_FIELD_LIMITS.title} disabled={!canWrite} />
            <FormSelect control={control} id="ddlDocumentAccessMode" name="accessMode" label="Access Mode" required placeholder="Select access mode" options={accessModes} searchable={false} disabled={!canWrite} />
            <FormSpan>
              <FormTextarea control={control} id="txtaDocumentDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={DOCUMENT_FIELD_LIMITS.description} showCount disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <Show when={used.link}>
          <FormSection id="sectionDocumentLink" title="Link">
            <FormGrid cols={3}>
              <FormRadioGroup control={control} id="rdoLinkType" name="linkType" legend="Link To" required inline options={LINK_TYPE_OPTIONS} disabled={!canWrite} fieldAligned />
              <FormSpan span={2}>
                <Show when={linkType === DOCUMENT_LINK_TYPE.portal}>
                  <FormSelect
                    control={control}
                    id="ddlPortalPage"
                    name="portalPath"
                    label="Portal Page"
                    required
                    placeholder="Select portal page"
                    options={portalPageChoices}
                    loading={portalPages.isLoading}
                    loadError={portalPages.error ? errorMessage(portalPages.error) : undefined}
                    hint="A page of this portal that opens inside the app."
                    disabled={!canWrite}
                  />
                </Show>
                <Show when={linkType === DOCUMENT_LINK_TYPE.web}>
                  <FormTextField control={control} id="txtLinkUrl" name="linkUrl" label="Web Address" required placeholder="Enter web address" maxLength={DOCUMENT_FIELD_LIMITS.linkUrl} hint="A website starting with https://, opened in a new tab." disabled={!canWrite} />
                </Show>
              </FormSpan>
            </FormGrid>
          </FormSection>
        </Show>
        <Show when={used.file}>
          <FormSection id="sectionDocumentFile" title="File" description={hasFiles ? 'One file per language. Choose a language and a file to add that language, or to replace its current file, when you save.' : undefined}>
            <Stack gap={4}>
              <Show when={id !== undefined && hasFiles}>
                <DocumentFilesTable documentId={id ?? 0} files={files} isPersonalised={savedPersonalised} fieldMaps={existing.data?.fieldMaps ?? []} canWrite={canWrite} busy={isSubmitting} pageTitle={PAGE_TITLE} />
              </Show>
              <Show when={canWrite}>
                <FormGrid cols={3}>
                  <FormSelect control={control} id="ddlDocumentLanguage" name="languageId" label="Language" placeholder="Select language" options={languages} />
                  <FormSpan span={2}>
                    <FormFileDropzone
                      control={control}
                      id="fileDocument"
                      name="file"
                      label={hasFiles ? 'Add Or Replace File' : 'File'}
                      required={!hasFiles}
                      hint={isPersonalised ? 'A PDF file with form fields, of at most 10 MB.' : fileHint}
                      extensions={documentFileExtensions(accessMode, isPersonalised)}
                      maxSizeMb={DOCUMENT_FILE_LIMITS.maxSizeMb}
                      onReject={(message) => { notify.warning(PAGE_TITLE, message) }}
                    />
                  </FormSpan>
                </FormGrid>
              </Show>
              <FormCheckbox
                control={control}
                id="chkIsPersonalised"
                name="isPersonalised"
                label="Pre-Fill With The Parishioner's Details"
                hint="Only for a PDF with form fields: each parishioner opens it filled with their own details. Map the fields of each PDF after saving."
                disabled={!canWrite}
              />
            </Stack>
          </FormSection>
        </Show>
        <Show when={used.form}>
          <FormSection id="sectionDocumentFormFields" title="Form Fields" description="Parishioners fill this form in the Documents Center; it has no file.">
            <Show when={id !== undefined} fallback={<Text tone="muted">Save the document to add its fields.</Text>}>
              <Row>
                <Button id="btnEditFormFields" variant="outline" startIcon={<Icon as={ListChecks} />} onClick={() => { goToFormFields(id ?? 0) }}>Edit Form Fields</Button>
              </Row>
            </Show>
          </FormSection>
        </Show>
        <FormSection id="sectionDocumentAudience" title="Audience">
          <Stack gap={4}>
            <FormRadioGroup control={control} id="rdoAudience" name="audience" legend="Who Can See It" required inline options={audiences} disabled={!canWrite} />
            <Show when={audience === DOCUMENT_AUDIENCE.selectedFamilies}>
              <DocumentAudienceFamilies control={control} canWrite={canWrite} pageTitle={PAGE_TITLE} />
            </Show>
          </Stack>
        </FormSection>
        <FormSection id="sectionDocumentPublishing" title="Publishing">
          <FormGrid cols={4}>
            <Show when={isNew}>
              <FormSelect control={control} id="ddlDocumentStatus" name="status" label="Status" required placeholder="Select status" options={statuses} searchable={false} clearable={false} disabled={!canWrite} />
            </Show>
            <Show when={isNew && isPublishedStatusText(status)}>
              <FormCheckbox control={control} id="chkNotifyParishioners" name="notifyParishioners" label="Notify Parishioners" hint="Sends a notification that the document is published." fieldAligned disabled={!canWrite} />
            </Show>
            <FormTextField control={control} id="dtpDocumentPublishFrom" name="publishFrom" label="Publish From" type="date" placeholder="Select publish from" disabled={!canWrite} />
            <FormTextField control={control} id="dtpDocumentExpireOn" name="expireOn" label="Expire On" type="date" placeholder="Select expire on" disabled={!canWrite} />
            <FormCheckbox control={control} id="chkDocumentFeatured" name="isFeatured" label="Featured" hint="Shown in Quick Access (at most 4 published documents)." fieldAligned disabled={!canWrite} />
            <FormTextField control={control} id="txtDocumentTag" name="tagText" label="Tag" placeholder="Enter tag" maxLength={DOCUMENT_FIELD_LIMITS.tagText} hint="A short label such as New or Updated." disabled={!canWrite} />
            <FormTextField control={control} id="dtpDocumentTagDate" name="tagDate" label="Show Tag Until" type="date" placeholder="Select show tag until" disabled={!canWrite} />
            <FormSpan span={2}>
              <FormCheckbox control={control} id="chkRemindDue" name="remindDue" label="Remind Parishioners Before The Tag Date" hint="Needs a tag and its show until date." fieldAligned disabled={!canWrite} />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextField control={control} id="txtDocumentKeywords" name="keywords" label="Keywords" placeholder="Enter keywords" maxLength={DOCUMENT_FIELD_LIMITS.keywords} hint="Words that help the search find this document; never shown." disabled={!canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionDocumentVisibleDetails" title="Visible Details" description="The details parishioners see with this document in the Documents Center.">
          <FormGrid cols={4}>
            <FormCheckbox control={control} id="chkShowDescription" name="showDescription" label="Description" disabled={!canWrite} />
            <FormCheckbox control={control} id="chkShowFileType" name="showFileType" label="File Type" disabled={!canWrite} />
            <FormCheckbox control={control} id="chkShowFileSize" name="showFileSize" label="File Size" disabled={!canWrite} />
            <FormCheckbox control={control} id="chkShowUpdatedDate" name="showUpdatedDate" label="Updated Date" disabled={!canWrite} />
            <FormCheckbox control={control} id="chkShowLanguage" name="showLanguage" label="Language" disabled={!canWrite} />
            <FormCheckbox control={control} id="chkShowUploadedBy" name="showUploadedBy" label="Uploaded By" disabled={!canWrite} />
            <FormCheckbox control={control} id="chkShowTag" name="showTag" label="Tag" disabled={!canWrite} />
          </FormGrid>
        </FormSection>
        <FormActions>
          <Show when={canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveDocument" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelDocument" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

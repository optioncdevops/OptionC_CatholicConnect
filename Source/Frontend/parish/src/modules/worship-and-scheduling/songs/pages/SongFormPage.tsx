import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea, QuickAddButton } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCreateSong, useSong, useSongCategories, useUpdateSong } from '../hooks/useSongs'
import type { SongFormValues } from '../types/Song.types'
import { emptySong, songCategoryOptions, songIdFromState, toSongFormValues, toSongInput, toSongUpdateInput } from '../utils/songUtils'
import { SONG_FIELD_LIMITS, songSchema } from '../validators/Song.validator'
import { SongCategoryDialog } from './partials/SongCategoryDialog'

const PAGE_TITLE = 'Song Details'

/**
 * Add (`/add-song`) and edit (`/edit-song`, the id in `location.state`) a song of the parish (legacy "Song Details"): the category (with the inline Add
 * Category of the legacy form), the song name, the link (an http or https address) and the lyrics. Cancel and a saved form return to the list.
 */
export default function SongFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/song-library')
  const isEdit = location.pathname === '/edit-song'
  const id = isEdit ? songIdFromState(location.state) : undefined
  const existing = useSong(id)
  const categories = useSongCategories()
  const create = useCreateSong()
  const update = useUpdateSong()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [categoryOpen, setCategoryOpen] = useState(false)
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toSongFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<SongFormValues>({
    resolver: zodResolver(songSchema),
    defaultValues: emptySong(),
    values,
  })
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/song-library') }
  //#endregion

  //#region Handlers
  const handleValid = async (v: SongFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toSongInput(v)) : await update.mutateAsync(toSongUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SongFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const categorySaved = (categoryId: number) => {
    setValue('categoryId', idToText(categoryId), { shouldDirty: true, shouldValidate: true })
    setCategoryOpen(false)
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/song-library" replace />
  if (categories.isLoading || (isEdit && existing.isLoading)) return <PageSpinner />
  if (categories.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(categories.error)}</Alert>
  if (isEdit && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formSong" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionSong" title="Song Details">
          <FormGrid>
            <FormSelect control={control} id="ddlSongCategory" name="categoryId" label="Category" required placeholder="Select category" options={songCategoryOptions(categories.data ?? [])}
              actionButton={access.canWrite ? <QuickAddButton id="ibtnAddSongCategory" label="Add Category" disabled={isSubmitting} onClick={() => { setCategoryOpen(true) }} /> : undefined} />
            <FormTextField control={control} id="txtSongName" name="title" label="Song Name" required autoFocus placeholder="Enter song name" maxLength={SONG_FIELD_LIMITS.title} />
            <FormSpan>
              <FormTextField control={control} id="txtSongLink" name="link" label="Song Link" required placeholder="Enter song link" maxLength={SONG_FIELD_LIMITS.link} />
            </FormSpan>
            <FormSpan>
              <FormTextarea control={control} id="txtaLyrics" name="lyrics" label="Lyrics" placeholder="Enter lyrics" rows={8} maxLength={SONG_FIELD_LIMITS.lyrics} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveSong" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelSong" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={categoryOpen}>
        <SongCategoryDialog open={categoryOpen} pageTitle={PAGE_TITLE} onSaved={categorySaved} onClose={() => { setCategoryOpen(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}

import { useState, type ReactNode } from 'react'
import { FileDown, Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormSection } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { saveFile } from '@app/utilities/fileDownload'
import { useJobCover, useJobFileDownload, useRemoveJobCover, useRemoveJobFile, useUploadJobCover, useUploadJobFile } from '../../hooks/useJobs'
import type { JobDetail } from '../../types/Job.types'
import { jobDescriptionFileName } from '../../utils/jobUtils'
import { JOB_FILE_LIMITS, JOB_HINTS, validateJobCover, validateJobDescriptionFile } from '../../validators/Job.validator'

export interface JobFilesStepProps {
  /** The step bar (Back, Next, Save, Publish, Cancel), drawn as the footer of this step's panel. */
  footer?: ReactNode
  /** The saved job; `undefined` on the add page before the first save (an upload needs the job id). */
  job: JobDetail | undefined
  pageTitle: string
  /** The form is being saved: the file actions wait. */
  busy: boolean
}

/** Which stored file a confirmation is about. */
type RemoveTarget = 'cover' | 'file' | null

/**
 * Step 8, Files: the cover photo (JPEG, PNG or WebP) and the job-description PDF (sizes in `JOB_FILE_LIMITS`). A chosen file is sent at once and replaces the
 * stored one; Remove deletes the stored file after a confirmation; the PDF is downloaded through the API. Before the first save the step only says so.
 */
export function JobFilesStep({ footer, job, pageTitle, busy }: JobFilesStepProps) {
  //#region Hooks
  const jobId = job?.id ?? 0
  const cover = useJobCover(jobId, job?.hasCover ?? false)
  const coverUrl = useObjectUrl(job?.hasCover ? cover.data : undefined)
  const uploadCover = useUploadJobCover()
  const removeCover = useRemoveJobCover()
  const uploadFile = useUploadJobFile()
  const removeFile = useRemoveJobFile()
  const { mutate: openFile, isPending: opening } = useJobFileDownload()
  //#endregion

  //#region States
  const [coverError, setCoverError] = useState<string>()
  const [fileError, setFileError] = useState<string>()
  const [toRemove, setToRemove] = useState<RemoveTarget>(null)
  //#endregion

  //#region Handlers
  const chooseCover = (next: File[]) => {
    const [file] = next
    const problem = file ? validateJobCover(file) : undefined
    setCoverError(problem)
    if (!file || problem || !job) return
    uploadCover.mutate({ jobId: job.id, file }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const chooseFile = (next: File[]) => {
    const [file] = next
    const problem = file ? validateJobDescriptionFile(file) : undefined
    setFileError(problem)
    if (!file || problem || !job) return
    uploadFile.mutate({ jobId: job.id, file }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const download = () => {
    if (!job) return
    openFile(job.id, {
      onSuccess: (content) => { saveFile(content, jobDescriptionFileName(job)) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const confirmRemove = () => {
    if (!job || toRemove === null) return
    const remove = toRemove === 'cover' ? removeCover : removeFile
    remove.mutate(job.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToRemove(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToRemove(null) },
    })
  }
  //#endregion

  //#region Render
  if (!job) {
    return (
      <FormSection footer={footer} id="sectionJobFiles" title="Files">
        <Alert tone="info" title="Files">Save the draft first: the cover photo and the job description can be added once the job is saved.</Alert>
      </FormSection>
    )
  }

  return (
    <FormSection footer={footer} id="sectionJobFiles" title="Files">
      <FormSection id="sectionJobCover" title="Cover Photo" description={JOB_HINTS.cover} level="secondary">
        <Stack gap={4}>
          <Show when={job.hasCover} fallback={<Text id="txtNoJobCover" tone="muted">No cover photo yet.</Text>}>
            <ImagePreview id="imgJobCoverEdit" src={coverUrl} alt={job.title} caption="Cover Photo" loading={cover.isLoading} aspect="banner" />
          </Show>
          <FileDropzone
            id="fileJobCover"
            label={job.hasCover ? 'Replace Cover Photo' : 'Upload Cover Photo'}
            value={[]}
            onChange={chooseCover}
            error={coverError}
            extensions={JOB_FILE_LIMITS.cover.extensions}
            maxSizeMb={JOB_FILE_LIMITS.cover.maxSizeMb}
          />
          <Show when={job.hasCover}>
            <Row gap={2}>
              <Button id="btnRemoveJobCover" variant="outline" startIcon={<Icon as={Trash2} />} disabled={busy || uploadCover.isPending} onClick={() => { setToRemove('cover') }}>Remove Cover Photo</Button>
            </Row>
          </Show>
        </Stack>
      </FormSection>
      <FormSection id="sectionJobDescriptionFile" title="Job Description" description={JOB_HINTS.description} level="secondary">
        <Stack gap={4}>
          <Show when={job.descriptionFileTitle} fallback={<Text id="txtNoJobDescriptionFile" tone="muted">No job description file yet.</Text>}>
            <Text id="txtJobDescriptionFileName" weight="medium" breakWords>{job.descriptionFileTitle}</Text>
          </Show>
          <FileDropzone
            id="fileJobDescription"
            label={job.descriptionFileTitle ? 'Replace Job Description' : 'Upload Job Description'}
            value={[]}
            onChange={chooseFile}
            error={fileError}
            extensions={JOB_FILE_LIMITS.description.extensions}
            maxSizeMb={JOB_FILE_LIMITS.description.maxSizeMb}
          />
          <Show when={job.descriptionFileTitle}>
            <Row gap={2}>
              <Button id="btnDownloadJobDescription" variant="outline" startIcon={<Icon as={FileDown} />} loading={opening} onClick={download}>Download</Button>
              <Button id="btnRemoveJobDescription" variant="outline" startIcon={<Icon as={Trash2} />} disabled={busy || uploadFile.isPending} onClick={() => { setToRemove('file') }}>Remove Job Description</Button>
            </Row>
          </Show>
        </Stack>
      </FormSection>
      <ConfirmDialog
        id="dlgRemoveJobFile"
        open={toRemove !== null}
        title={toRemove === 'cover' ? 'Remove Cover Photo' : 'Remove Job Description'}
        message={toRemove === 'cover' ? 'Are you sure to delete this cover photo? This cannot be undone.' : 'Are you sure to delete this job description file? This cannot be undone.'}
        confirmLabel="Delete"
        tone="danger"
        loading={removeCover.isPending || removeFile.isPending}
        onConfirm={confirmRemove}
        onCancel={() => { setToRemove(null) }}
      />
    </FormSection>
  )
  //#endregion
}

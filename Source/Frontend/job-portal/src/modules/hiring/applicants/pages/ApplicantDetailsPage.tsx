import { useMemo, useState } from 'react'
import { ArrowLeft, Ban, FileDown, NotebookPen, UserCheck } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { RowList } from '@app/components/workspace'
import { Alert, Badge, Button, Icon, PageSpinner, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { useAddApplicantNote, useApplicant, useApplicantFileDownload, useCancelInterview, useChangeApplicantStatus } from '../hooks/useApplicants'
import type { InterviewView, NoteFormValues, StatusChangeTarget } from '../types/Applicant.types'
import {
  APPLICANT_PATHS, DEFAULT_ANSWER_FILE, DEFAULT_RESUME_FILE, applicantNameOf, applicantStatusName, applicantStatusTone, downloadName, idFromState, instantText, isConflict,
  resumeText, statusActions, toAnswerViews, toCancelInput, toHistoryItems, toNoteInput, toNoteItems, toSnapshot, toSnapshotView, toStatusInput,
} from '../utils/applicantUtils'
import { APPLICANT_STATUS, HIRING_HINTS } from '../validators/Applicant.validator'
import { InterviewList } from './partials/InterviewList'
import { MessageThread } from './partials/MessageThread'
import { NoteModal } from './partials/NoteModal'
import { ProfileSnapshotView } from './partials/ProfileSnapshotView'
import { ProposeInterviewModal } from './partials/ProposeInterviewModal'

const PAGE_TITLE = 'Applicant Details'

/**
 * Applicant Details (`/applicant-details`, the application id in `location.state`, posters only; PHASE.md JP5 F2 to F5): the status with the actions the
 * API allows (`allowedStatuses`, each with an optional private note, sent with the status the poster saw), the profile as it was sent, the cover letter,
 * the résumé and the file answers (downloaded through the API), the answers with the screen-out mark, the messages, the interviews (propose, cancel),
 * the private notes and the history. A withdrawn application (D5-15) shows only the name, the dates, the history and the notes; its thread is read only.
 * Another unit's application shows the API's 404 text.
 */
export default function ApplicantDetailsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = idFromState(state, 'id')
  const applicant = useApplicant(id)
  const changeStatus = useChangeApplicantStatus()
  const addNote = useAddApplicantNote()
  const cancelInterview = useCancelInterview()
  const { mutate: download, isPending: downloading } = useApplicantFileDownload()
  //#endregion

  //#region States
  const [statusTarget, setStatusTarget] = useState<StatusChangeTarget | null>(null)
  const [addingNote, setAddingNote] = useState(false)
  const [toCancel, setToCancel] = useState<InterviewView | null>(null)
  const [proposeFor, setProposeFor] = useState<number | null>(null)
  //#endregion

  //#region Functions
  const detail = applicant.data
  const snapshot = useMemo(() => (detail ? toSnapshot(detail) : null), [detail])
  const snapshotView = useMemo(() => (snapshot ? toSnapshotView(snapshot) : null), [snapshot])
  const answers = useMemo(() => toAnswerViews(detail?.answers ?? []), [detail])
  const history = useMemo(() => toHistoryItems(detail?.history ?? []), [detail])
  const notes = useMemo(() => toNoteItems(detail?.notes ?? []), [detail])
  //#endregion

  //#region Handlers
  const submitStatus = async (values: NoteFormValues) => {
    if (!detail || !statusTarget) return
    try {
      notify.result(PAGE_TITLE, await changeStatus.mutateAsync(toStatusInput(detail, statusTarget, values)))
      setStatusTarget(null)
    } catch (e) {
      if (!isConflict(e)) throw e
      // The application changed since it was read (or was withdrawn): the API's message, then the page reads it again (the mutation refreshes).
      notify.failure(PAGE_TITLE, e)
      setStatusTarget(null)
    }
  }

  const submitNote = async (values: NoteFormValues) => {
    if (!detail) return
    notify.result(PAGE_TITLE, await addNote.mutateAsync(toNoteInput(detail.applicationId, values)))
    setAddingNote(false)
  }

  const submitCancel = async (values: NoteFormValues) => {
    if (!toCancel) return
    try {
      notify.result(PAGE_TITLE, await cancelInterview.mutateAsync(toCancelInput(toCancel.id, values)))
      setToCancel(null)
    } catch (e) {
      if (!isConflict(e)) throw e
      notify.failure(PAGE_TITLE, e)
      setToCancel(null)
    }
  }

  const downloadFile = (fileId: number, displayName: string | null | undefined, fallback: string) => {
    if (!detail) return
    download({ applicationId: detail.applicationId, fileId }, {
      onSuccess: (content) => { saveFile(content, downloadName(displayName, fallback)) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const back = () => { void navigate(APPLICANT_PATHS.list, { state: detail ? { jobId: detail.jobId } : undefined }) }
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={APPLICANT_PATHS.list} replace />
  if (applicant.isLoading) return <PageSpinner />
  const backButton = <Button id="btnBackToApplicants" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={back}>Back</Button>
  if (applicant.error || !detail) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={backButton} />
        <Alert tone="warning" title={PAGE_TITLE}>{errorMessage(applicant.error)}</Alert>
      </Stack>
    )
  }

  const withdrawn = detail.status === APPLICANT_STATUS.withdrawn
  const resume = detail.resume
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2} wrap>
            {statusActions(detail).map((target) => (
              <Button key={target.newStatus} id={`btnStatus${target.label.replace(/\s/g, '')}`} variant={target.newStatus === APPLICANT_STATUS.notSelected ? 'outline' : 'primary'}
                startIcon={<Icon as={target.newStatus === APPLICANT_STATUS.notSelected ? Ban : UserCheck} />} onClick={() => { setStatusTarget(target) }}>{target.label}</Button>
            ))}
            <Button id="btnAddApplicantNote" variant="outline" startIcon={<Icon as={NotebookPen} />} onClick={() => { setAddingNote(true) }}>Add Note</Button>
            {backButton}
          </Row>
        }
      />
      <Show when={withdrawn}>
        <Alert tone="info" title={PAGE_TITLE}>{HIRING_HINTS.withdrawn}</Alert>
      </Show>
      <Show when={detail.isUnderAge}>
        <Alert tone="warning" title="Under 18">{HIRING_HINTS.underAge}</Alert>
      </Show>
      <PagePanel>
        <SecondaryCard
          id="cardApplicantSummary"
          title={applicantNameOf(detail, snapshot)}
          description={detail.jobTitle}
          actions={
            <Row gap={2} wrap>
              <Badge tone={applicantStatusTone(detail.status)} dot>{applicantStatusName(detail.status)}</Badge>
              {detail.isNotQualified ? <Badge tone="warning">Not Qualified</Badge> : null}
              {detail.isUnderAge ? <Badge tone="danger">Under 18</Badge> : null}
            </Row>
          }
        >
          <Grid cols={3}>
            <Fact id="txtApplicantAppliedAt" label="Applied" value={instantText(detail.appliedAt)} />
            <Fact id="txtApplicantFirstViewedAt" label="First Viewed" value={instantText(detail.firstViewedAt)} />
            <Fact id="txtApplicantStatus" label="Status" value={applicantStatusName(detail.status)} />
            <Show when={withdrawn}>
              <Fact id="txtApplicantWithdrawnAt" label="Withdrawn" value={instantText(detail.withdrawnAt)} />
            </Show>
          </Grid>
        </SecondaryCard>
        {snapshotView ? <ProfileSnapshotView view={snapshotView} /> : null}
        <Show when={!withdrawn}>
          <SecondaryCard
            id="cardApplicantApplication"
            title="Application"
            actions={
              <Show when={resume}>
                <Button id="btnDownloadResume" variant="outline" startIcon={<Icon as={FileDown} />} loading={downloading}
                  onClick={() => { if (resume) downloadFile(resume.fileId, resume.displayName, DEFAULT_RESUME_FILE) }}>Download Résumé</Button>
              </Show>
            }
          >
            <Stack gap={4}>
              <Grid cols={2}>
                <Fact id="txtApplicantResume" label="Résumé" value={resumeText(detail)} />
              </Grid>
              <Fact id="txtApplicantCoverLetter" label="Cover Letter" value={detail.coverLetter ?? ''} multiline />
              <Show when={answers.length > 0}>
                <TertiaryCard id="cardApplicantAnswers" title="Answers">
                  <Stack gap={4}>
                    {answers.map((answer, index) => (
                      <Stack key={answer.key} gap={2}>
                        <Fact id={`txtApplicantAnswer${String(index + 1)}`} label={answer.question} value={answer.answer} multiline />
                        <Row gap={2} wrap>
                          {answer.screenedOut ? <Badge tone="warning">Screen Out</Badge> : null}
                          {answer.file ? (
                            <Button id={`btnDownloadAnswer${String(index + 1)}`} variant="outline" size="sm" startIcon={<Icon as={FileDown} />} loading={downloading}
                              onClick={() => { if (answer.file) downloadFile(answer.file.fileId, answer.file.displayName, DEFAULT_ANSWER_FILE) }}>Download File</Button>
                          ) : null}
                        </Row>
                      </Stack>
                    ))}
                  </Stack>
                </TertiaryCard>
              </Show>
            </Stack>
          </SecondaryCard>
        </Show>
        <MessageThread applicationId={detail.applicationId} canSend={detail.canMessage} pageTitle={PAGE_TITLE} />
        <InterviewList interviews={detail.interviews} canPropose={detail.canProposeInterview} onPropose={() => { setProposeFor(detail.applicationId) }} onCancel={setToCancel} />
        <SecondaryCard id="cardApplicantNotesHistory" title="Notes And History" description={HIRING_HINTS.notePrivate}>
          <Stack gap={4}>
            <TertiaryCard id="cardApplicantNotes" title="Notes">
              <Show when={notes.length > 0} fallback={<Text tone="subtle">-</Text>}>
                <RowList id="rowApplicantNotes" items={notes} />
              </Show>
            </TertiaryCard>
            <TertiaryCard id="cardApplicantHistory" title="History">
              <Show when={history.length > 0} fallback={<Text tone="subtle">-</Text>}>
                <RowList id="rowApplicantHistory" items={history} />
              </Show>
            </TertiaryCard>
          </Stack>
        </SecondaryCard>
      </PagePanel>
      <NoteModal
        id="dlgChangeApplicantStatus"
        idName="ChangeApplicantStatus"
        open={statusTarget !== null}
        title={statusTarget?.label ?? ''}
        description={applicantNameOf(detail, snapshot)}
        required={false}
        hint={HIRING_HINTS.notePrivate}
        submitLabel={statusTarget?.label ?? ''}
        submitIcon={<Icon as={UserCheck} />}
        pageTitle={PAGE_TITLE}
        onSubmit={submitStatus}
        onClose={() => { setStatusTarget(null) }}
      />
      <NoteModal
        id="dlgAddApplicantNote"
        idName="AddApplicantNote"
        open={addingNote}
        title="Add Note"
        description={applicantNameOf(detail, snapshot)}
        required
        hint={HIRING_HINTS.notePrivate}
        submitLabel="Save"
        submitIcon={<Icon as={NotebookPen} />}
        pageTitle={PAGE_TITLE}
        onSubmit={submitNote}
        onClose={() => { setAddingNote(false) }}
      />
      <NoteModal
        id="dlgCancelInterview"
        idName="CancelInterview"
        open={toCancel !== null}
        title="Cancel Interview"
        description={toCancel?.title}
        required={false}
        hint={HIRING_HINTS.cancelInterview}
        submitLabel="Cancel Interview"
        submitIcon={<Icon as={Ban} />}
        submitTone="danger"
        pageTitle={PAGE_TITLE}
        onSubmit={submitCancel}
        onClose={() => { setToCancel(null) }}
      />
      <ProposeInterviewModal applicationId={proposeFor} pageTitle={PAGE_TITLE} onClose={() => { setProposeFor(null) }} />
    </Stack>
  )
  //#endregion
}

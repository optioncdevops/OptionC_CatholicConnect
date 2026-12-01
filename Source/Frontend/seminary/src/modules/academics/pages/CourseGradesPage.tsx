import { useEffect, useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Lock, Save, Send, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField, Select } from '@app/components/formControls'
import { IdentityCard, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useCourse, useSaveGrades } from '../hooks/useAcademics'
import type { GradeDraft, GradeRow } from '../types/Academics.types'
import { ACADEMICS_PATHS, SEMESTER_TONE, semesterLabel, toGradeDrafts } from '../utils/academicsUtils'
import { ACADEMICS_FIELD_LIMITS, ACADEMICS_MESSAGES, isCommentTooLong } from '../validators/Academics.validator'

const PAGE_TITLE = 'Enter Grades'

/**
 * Enter Grades of one course: a grade from the seminary's grade scale (Settings) and a comment per seminarian; Save keeps them, Submit Grades hands them in
 * (every man needs a grade). A Faculty member grades only his own courses; after Lock Semester the page is read only.
 */
export default function CourseGradesPage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data, isLoading, error } = useCourse(id)
  const save = useSaveGrades()
  //#endregion

  //#region States
  const [drafts, setDrafts] = useState<GradeDraft[]>([])
  const [dirty, setDirty] = useState(false)
  //#endregion

  //#region Effects
  useEffect(() => {
    setDrafts(toGradeDrafts(data?.rows ?? []))
    setDirty(false)
  }, [data])
  //#endregion

  //#region Functions
  const canEdit = data?.canEdit ?? false
  const draftOf = (seminarianId: number) => drafts.find((draft) => draft.seminarianId === seminarianId)
  const change = (seminarianId: number, patch: Partial<GradeDraft>) => {
    setDrafts((current) => current.map((draft) => (draft.seminarianId === seminarianId ? { ...draft, ...patch } : draft)))
    setDirty(true)
  }
  const entered = drafts.filter((draft) => draft.grade !== null).length
  //#endregion

  //#region Handlers
  const handleSave = (submit: boolean) => {
    if (!id) return
    if (drafts.some((draft) => isCommentTooLong(draft.comment))) {
      notify.error(PAGE_TITLE, ACADEMICS_MESSAGES.commentTooLong)
      return
    }
    save.mutate({ id, rows: drafts, submit }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setDirty(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  // Built on every render: the grade and comment cells read the drafts of this render.
  const columns: ColumnDef<GradeRow>[] = [
    { id: 'name', header: 'Seminarian', accessorKey: 'name', cell: ({ row }) => <Text weight="semibold">{row.original.name}</Text> },
    { id: 'yearLevel', header: 'Year Level', accessorKey: 'yearLevel' },
    {
      id: 'grade',
      header: 'Grade',
      enableSorting: false,
      cell: ({ row }) => (canEdit
        ? <Select id={`ddlGrade${String(row.original.seminarianId)}`} label={`Grade For ${row.original.name}`} hideLabel compact placeholder="Select grade" options={data?.grades ?? []} value={draftOf(row.original.seminarianId)?.grade ?? null} onChange={(grade) => { change(row.original.seminarianId, { grade }) }} searchable={false} />
        : <Badge tone={row.original.grade === 'I' ? 'warning' : 'primary'}>{row.original.grade ?? '-'}</Badge>),
    },
    {
      id: 'comment',
      header: 'Comment',
      enableSorting: false,
      cell: ({ row }) => (canEdit
        ? <InputField id={`txtGradeComment${String(row.original.seminarianId)}`} name={`txtGradeComment${String(row.original.seminarianId)}`} label={`Comment For ${row.original.name}`} hideLabel hideFeedback placeholder="Enter comment" maxLength={ACADEMICS_FIELD_LIMITS.comment} value={draftOf(row.original.seminarianId)?.comment ?? ''} onChange={(e) => { change(row.original.seminarianId, { comment: e.target.value }) }} />
        : <Text tone="muted">{row.original.comment || '-'}</Text>),
    },
    { id: 'savedOn', header: 'Last Saved', accessorFn: (row) => row.savedOn ?? '', cell: ({ row }) => formatDate(row.original.savedOn) || '-' },
  ]
  //#endregion

  //#region Render
  if (!id) return <Navigate to={ACADEMICS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const course = data?.course
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={course ? `${PAGE_TITLE} · ${course.code}` : PAGE_TITLE} breadcrumbs={[{ label: 'Academics', to: ACADEMICS_PATHS.list }, { label: PAGE_TITLE }]} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {data && course ? (
        <>
          <IdentityCard
            id="cardCourse"
            title={`${course.code} · ${course.title}`}
            subtitle={semesterLabel(data.semester)}
            icon={<Icon as={Lock} size="lg" />}
            facts={[{ label: 'Area', value: course.area }, { label: 'Credit Hours', value: intToText(course.credits) }, { label: 'Faculty', value: course.faculty }, { label: 'Grades Entered', value: `${intToText(entered)}/${intToText(drafts.length)}` }]}
            aside={<Badge tone={SEMESTER_TONE[data.semester.status]} dot>{data.semester.status}</Badge>}
          />
          <Show when={!canEdit}>
            <Alert tone="info" title="Semester Locked">Grades can no longer change. The passing grades are on the seminarians' transcripts.</Alert>
          </Show>
          <Show when={canEdit && course.submitted}>
            <Alert tone="success" title="Grades Submitted">The grades can still be corrected until the semester is locked.</Alert>
          </Show>
          <PrimaryCard id="cardGrades" title="Grades" description="Only the grade is recorded; there is no GPA." flush>
            <DataTable id="tblGrades" columns={columns} data={data.rows} getRowId={(row) => String(row.seminarianId)} loading={save.isPending} searchable={false} columnMenu={false} embedded emptyTitle="Nobody Enrolled" emptyDescription="The Admin enrolls seminarians on Courses And Grades." />
          </PrimaryCard>
          <Show when={canEdit}>
            <Row justify="center" gap={2}>
              <Text size="xs" tone="muted">{dirty ? 'Unsaved changes.' : 'No changes yet.'}</Text>
              <Button id="btnSaveGrades" startIcon={<Icon as={Save} />} loading={save.isPending && save.variables.submit === false} disabled={!dirty} onClick={() => { handleSave(false) }}>Save</Button>
              <Button id="btnSubmitGrades" variant="success" startIcon={<Icon as={Send} />} loading={save.isPending && save.variables.submit} disabled={drafts.length === 0} onClick={() => { handleSave(true) }}>Submit Grades</Button>
              <Button id="btnCancelGrades" variant="outline" startIcon={<Icon as={X} />} onClick={() => { void navigate(ACADEMICS_PATHS.list) }}>Cancel</Button>
            </Row>
          </Show>
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}

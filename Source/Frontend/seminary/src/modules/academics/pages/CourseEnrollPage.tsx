import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { UserMinus, UserPlus, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormMultiSelect, FormRadioGroup, FormSelect } from '@app/components/formControls'
import { IdentityCard, PageHeader, PagePanel, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useAcademicsLookups, useCourse, useEnroll, useRemoveEnrollment } from '../hooks/useAcademics'
import type { EnrollValues, GradeRow } from '../types/Academics.types'
import { ACADEMICS_PATHS, ENROLL_MODE_OPTIONS, SEMESTER_LOCKED, creditsText, gradeText, semesterLabel, semesterStatusLabel, semesterTone } from '../utils/academicsUtils'
import { enrollSchema } from '../validators/Academics.validator'

const PAGE_TITLE = 'Enroll Seminarians'

const EMPTY: EnrollValues = { mode: 'yearLevel', yearLevelId: '', seminarianIds: [] }

/**
 * Enroll Seminarians of one course (Administration group; the course id in `location.state`): a whole year level or men picked one by one, and the enrolled list
 * with Remove (the man's grade in this course goes too). After Lock Semester the page is read only.
 */
export default function CourseEnrollPage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data, isLoading, error } = useCourse(id)
  const { data: lookups } = useAcademicsLookups()
  const enroll = useEnroll()
  const unenroll = useRemoveEnrollment()
  //#endregion

  //#region States
  const [toRemove, setToRemove] = useState<GradeRow | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<EnrollValues>({ resolver: zodResolver(enrollSchema), mode: 'onBlur', defaultValues: EMPTY })
  const mode = useWatch({ control, name: 'mode' })
  //#endregion

  //#region Functions
  const course = data?.course ?? null
  const enrolled = data?.enrollments ?? []
  const canChange = (lookups?.caller.canAdminister ?? false) && course !== null && course.semesterStatus !== SEMESTER_LOCKED
  const enrolledIds = new Set(enrolled.map((row) => row.seminarianId))
  const yearLevels = lookups?.yearLevels ?? []
  const yearLevelOptions = yearLevels.map((level) => ({ value: String(level.id), label: level.name }))
  const candidates = (lookups?.seminarians ?? []).filter((person) => !enrolledIds.has(person.id))
    .map((person) => ({ value: String(person.id), label: person.name, description: yearLevels.find((level) => level.id === person.yearLevelId)?.name }))
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!id) return
    const byYearLevel = values.mode === 'yearLevel'
    const seminarianIds = byYearLevel ? [] : values.seminarianIds.map(toPositiveInt).filter((seminarianId): seminarianId is number => seminarianId !== undefined)
    enroll.mutate({ courseId: id, yearLevelId: byYearLevel ? toPositiveInt(values.yearLevelId) ?? null : null, seminarianIds }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); reset({ ...values, seminarianIds: [] }) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, (errors) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) })

  const handleRemove = () => {
    if (!id || !toRemove) return
    unenroll.mutate({ courseId: id, seminarianId: toRemove.seminarianId }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToRemove(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToRemove(null) },
    })
  }
  //#endregion

  //#region Columns
  // Built on every render (a course has a few dozen men at most): Remove reads `canChange` of this render.
  const columns: ColumnDef<GradeRow>[] = [
    { id: 'name', header: 'Seminarian', accessorKey: 'name', cell: ({ row }) => <Text weight="semibold">{row.original.name}</Text> },
    { id: 'yearLevel', header: 'Year Level', accessorFn: (row) => row.yearLevel ?? '' },
    { id: 'grade', header: 'Grade', enableSorting: false, accessorFn: (row) => gradeText(row), cell: ({ row }) => gradeText(row.original) || '-' },
    ...(canChange ? [actionsColumn<GradeRow>((row) => [
      { key: 'remove', id: 'menuItemRemoveEnrollment', label: 'Remove', icon: <Icon as={UserMinus} />, tone: 'danger' as const, onSelect: () => { setToRemove(row) } },
    ], (row) => row.name)] : []),
  ]
  //#endregion

  //#region Render
  if (!id) return <Navigate to={ACADEMICS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={course ? `${PAGE_TITLE} · ${course.courseCode}` : PAGE_TITLE} breadcrumbs={[{ label: 'Academics', to: ACADEMICS_PATHS.list }, { label: PAGE_TITLE }]} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {course ? (
        <PagePanel
          footer={(
            <FormActions variant="footer">
              <Show when={canChange}>
                <Button id="btnEnroll" type="submit" form="formEnroll" startIcon={<Icon as={UserPlus} />} loading={enroll.isPending}>Enroll</Button>
              </Show>
              <Button id="btnCancelEnroll" variant="outline" startIcon={<Icon as={X} />} onClick={() => { void navigate(ACADEMICS_PATHS.list) }}>Cancel</Button>
            </FormActions>
          )}
        >
          <IdentityCard
            id="cardCourse"
            title={`${course.courseCode} · ${course.title}`}
            subtitle={semesterLabel(course)}
            icon={<Icon as={UserPlus} size="lg" />}
            facts={[{ label: 'Area', value: course.areaName }, { label: 'Credit Hours', value: creditsText(course.creditHours) }, { label: 'Faculty', value: course.facultyName ?? '' }, { label: 'Enrolled', value: intToText(enrolled.length) }]}
            aside={<Badge tone={semesterTone(course.semesterStatus)} dot>{semesterStatusLabel(course.semesterStatus)}</Badge>}
          />
          <Show when={course.semesterStatus === SEMESTER_LOCKED}>
            <Alert tone="info" title="Semester Locked">Enrollment can no longer change.</Alert>
          </Show>
          <Show when={canChange}>
            <SecondaryCard id="cardEnroll" title="Enroll" description="A whole year level, or seminarians picked one by one.">
              <Form id="formEnroll" onSubmit={(e) => { void submit(e) }}>
                <FormGrid cols={2}>
                  <FormRadioGroup control={control} id="rdoEnrollMode" name="mode" legend="Enroll" options={ENROLL_MODE_OPTIONS} inline />
                  <Show when={mode === 'yearLevel'}>
                    <FormSelect control={control} id="ddlEnrollYearLevel" name="yearLevelId" label="Year Level" placeholder="Select year level" options={yearLevelOptions} searchable={false} clearable={false} required />
                  </Show>
                  <Show when={mode === 'pick'}>
                    <FormMultiSelect control={control} id="ddlEnrollSeminarians" name="seminarianIds" label="Seminarians" placeholder="Select seminarians" options={candidates} required />
                  </Show>
                </FormGrid>
              </Form>
            </SecondaryCard>
          </Show>
          <SecondaryCard id="cardEnrolled" title={`Enrolled (${intToText(enrolled.length)})`} flush>
            <DataTable id="tblEnrolled" columns={columns} data={enrolled} getRowId={(row) => String(row.seminarianId)} loading={enroll.isPending || unenroll.isPending} searchable={false} columnMenu={false} embedded emptyTitle="Nobody Enrolled Yet" />
          </SecondaryCard>
        </PagePanel>
      ) : null}
      <ConfirmDialog
        id="dlgRemoveEnrollment"
        open={toRemove !== null}
        title="Remove From Course"
        message="Are you sure to remove this seminarian from the course? The grade in this course is removed too."
        recordName={course?.courseCode}
        confirmLabel="Remove"
        tone="danger"
        loading={unenroll.isPending}
        onConfirm={handleRemove}
        onCancel={() => { setToRemove(null) }}
      />
    </Stack>
  )
  //#endregion
}

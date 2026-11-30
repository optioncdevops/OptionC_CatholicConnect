import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { CalendarPlus, ClipboardList, Lock, Pencil, Plus, UserPlus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useCourses } from '../../hooks/useAcademics'
import type { AcademicsLookups, CourseRow, Semester } from '../../types/Academics.types'
import { ACADEMICS_PATHS, SEMESTER_TONE, defaultSemester, semesterLabel, yearOptions } from '../../utils/academicsUtils'
import { CourseModal } from './CourseModal'
import { EnrollModal } from './EnrollModal'
import { LockSemesterModal } from './LockSemesterModal'
import { SemesterModal } from './SemesterModal'

const TITLE = 'Courses And Grades'

/**
 * Courses And Grades of one semester: the Academic Year and Semester selectors with the semester status, and its courses. The Administration group sets up
 * semesters, adds courses, enrolls seminarians and locks the semester; a Faculty member sees only his own courses and enters their grades until the lock.
 */
export function CoursesTab({ semesters, lookups }: { semesters: Semester[]; lookups: AcademicsLookups | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [chosenId, setChosenId] = useState<number | null>(null)
  const [courseOpen, setCourseOpen] = useState(false)
  const [editing, setEditing] = useState<CourseRow | null>(null)
  const [enrolling, setEnrolling] = useState<CourseRow | null>(null)
  const [semesterOpen, setSemesterOpen] = useState(false)
  const [locking, setLocking] = useState<Semester | null>(null)
  //#endregion

  //#region Functions
  const semester = semesters.find((item) => item.id === chosenId) ?? defaultSemester(semesters)
  const year = semester?.year ?? ''
  const termOptions = semesters.filter((item) => item.year === year).map((item) => ({ value: String(item.id), label: item.term }))
  const { data: courses = [], isLoading, isFetching, error, refetch } = useCourses(semester?.id)
  const canAdminister = lookups?.canAdminister ?? false
  const locked = semester?.status === 'Locked'
  const changeYear = (value: string | null) => { setChosenId(semesters.find((item) => item.year === value)?.id ?? null) }
  const changeTerm = (value: string | null) => { setChosenId(semesters.find((item) => String(item.id) === value)?.id ?? null) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CourseRow>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code', cell: ({ row }) => <Text weight="semibold">{row.original.code}</Text> },
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'area', header: 'Area', accessorKey: 'area', cell: ({ row }) => <Badge tone="primary">{row.original.area}</Badge> },
    { id: 'credits', header: 'Credit Hours', accessorKey: 'credits', meta: { align: 'center' } },
    { id: 'faculty', header: 'Faculty', accessorKey: 'faculty' },
    { id: 'enrolled', header: 'Enrolled', accessorKey: 'enrolled', meta: { align: 'center' } },
    {
      id: 'gradesEntered',
      header: 'Grades Entered',
      accessorFn: (course) => course.gradesEntered,
      meta: { align: 'center' },
      cell: ({ row }) => (
        <Badge tone={row.original.enrolled > 0 && row.original.gradesEntered === row.original.enrolled ? 'success' : 'warning'}>
          {intToText(row.original.gradesEntered)}/{intToText(row.original.enrolled)}
        </Badge>
      ),
    },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (course) => (course.semesterStatus === 'Locked' ? 'Locked' : course.submitted ? 'Submitted' : 'In Progress'),
      cell: ({ row }) => {
        const course = row.original
        if (course.semesterStatus === 'Locked') return <Badge tone="success" dot>Locked</Badge>
        return course.submitted ? <Badge tone="info" dot>Submitted</Badge> : <Badge tone="neutral" dot>In Progress</Badge>
      },
    },
    actionsColumn<CourseRow>((course) => {
      const closed = course.semesterStatus === 'Locked'
      return [
        { key: 'grades', id: 'menuItemEnterGrades', label: closed ? 'View Grades' : 'Enter Grades', icon: <Icon as={ClipboardList} />, onSelect: () => { void navigate(ACADEMICS_PATHS.grades, { state: { id: course.id } }) } },
        ...(canAdminister ? [
          { key: 'edit', id: 'menuItemEditCourse', label: 'Edit', icon: <Icon as={Pencil} />, disabled: closed, disabledReason: 'The Semester Is Locked.', onSelect: () => { setEditing(course); setCourseOpen(true) } },
          { key: 'enroll', id: 'menuItemEnrollSeminarians', label: 'Enroll Seminarians', icon: <Icon as={UserPlus} />, disabled: closed, disabledReason: 'The Semester Is Locked.', onSelect: () => { setEnrolling(course) } },
        ] : []),
      ]
    }, (course) => course.code),
  ], [navigate, canAdminister])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={locked}>
        <Alert tone="info" title="Semester Locked">Grades can no longer change; the credits are totalled on the transcripts.</Alert>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCourses"
        columns={columns}
        data={courses}
        getRowId={(course) => String(course.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="courses"
        filters={(
          <Row gap={3} wrap align="end">
            <Select id="filterAcademicYear" label="Academic Year" placeholder="Select academic year" options={yearOptions(semesters)} value={year} onChange={changeYear} searchable={false} clearable={false} />
            <Select id="filterSemester" label="Semester" placeholder="Select semester" options={termOptions} value={semester ? String(semester.id) : null} onChange={changeTerm} searchable={false} clearable={false} />
            <Show when={semester}>
              <Row gap={2}>
                <Text size="sm" tone="muted">{semester ? semesterLabel(semester) : ''}</Text>
                {semester ? <Badge tone={SEMESTER_TONE[semester.status]} dot>{semester.status}</Badge> : null}
              </Row>
            </Show>
          </Row>
        )}
        toolbarActions={canAdminister ? (
          <Row gap={2}>
            <Button id="btnSetUpSemester" size="sm" variant="outline" startIcon={<Icon as={CalendarPlus} />} onClick={() => { setSemesterOpen(true) }}>Set Up Semester</Button>
            <Button id="btnAddCourse" size="sm" startIcon={<Icon as={Plus} />} disabled={!semester || locked} onClick={() => { setEditing(null); setCourseOpen(true) }}>Add Course</Button>
            <Button id="btnLockSemester" size="sm" variant="danger" startIcon={<Icon as={Lock} />} disabled={!semester || locked} onClick={() => { setLocking(semester ?? null) }}>Lock Semester</Button>
          </Row>
        ) : undefined}
        emptyTitle="No Courses"
        emptyDescription={canAdminister ? 'Add the first course of this semester.' : 'You teach no course in this semester.'}
      />
      <CourseModal open={courseOpen} course={editing} semesterId={semester?.id ?? 0} lookups={lookups} onClose={() => { setCourseOpen(false) }} />
      <EnrollModal course={enrolling} lookups={lookups} onClose={() => { setEnrolling(null) }} />
      <SemesterModal open={semesterOpen} onClose={() => { setSemesterOpen(false) }} onCreated={setChosenId} />
      <LockSemesterModal semester={locking} onClose={() => { setLocking(null) }} />
    </Stack>
  )
  //#endregion
}

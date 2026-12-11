import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { CalendarPlus, ClipboardList, Lock, Pencil, Plus, UserPlus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterAction, FilterButtons, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useCourses } from '../../hooks/useAcademics'
import type { AcademicsLookups, CourseRow, Semester } from '../../types/Academics.types'
import { ACADEMICS_PATHS, SEMESTER_LOCKED, creditsText, defaultSemester, semesterLabel, semesterStatusLabel, semesterTone, termLabel, toPageQuery, yearOptions } from '../../utils/academicsUtils'
import { CourseModal } from './CourseModal'
import { LockSemesterModal } from './LockSemesterModal'
import { SemesterModal } from './SemesterModal'

const TITLE = 'Courses And Grades'

/**
 * Courses And Grades of one semester: the Academic Year and Semester selectors with the semester status, and its courses (paged on the server). The Administration
 * group sets up semesters, adds courses, enrolls seminarians and locks the semester; a Faculty member sees only his own courses and enters their grades until the lock.
 */
export function CoursesTab({ lookups, pageTitle }: { lookups: AcademicsLookups | undefined; /** The page title: this tab draws the page header, so its semester actions sit on the right of the title band. */ pageTitle: string }) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [chosenId, setChosenId] = useState<number | null>(null)
  const [draftYear, setDraftYear] = useState<string | null>(null)
  const [draftTerm, setDraftTerm] = useState<string | null>(null)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [courseOpen, setCourseOpen] = useState(false)
  const [editing, setEditing] = useState<CourseRow | null>(null)
  const [semesterOpen, setSemesterOpen] = useState(false)
  const [locking, setLocking] = useState<Semester | null>(null)
  //#endregion

  //#region Functions
  const semesters = useMemo(() => lookups?.semesters ?? [], [lookups])
  const semester = semesters.find((item) => item.id === chosenId) ?? defaultSemester(semesters)
  const yearId = semester ? String(semester.academicYearId) : null
  const selectedYear = draftYear ?? yearId
  const selectedTerm = draftTerm ?? (draftYear === null && semester ? String(semester.id) : null)
  const termOptions = semesters.filter((item) => String(item.academicYearId) === selectedYear).map((item) => ({ value: String(item.id), label: termLabel(item.term) }))
  const { data, isLoading, isFetching, error, refetch } = useCourses({ ...toPageQuery(state), semesterId: semester?.id ?? 0 })
  const canAdminister = lookups?.caller.canAdminister ?? false
  const locked = semester?.status === SEMESTER_LOCKED
  const choose = (id: number | null) => { setChosenId(id); setDraftYear(null); setDraftTerm(null); setState((current) => ({ ...current, pageIndex: 0 })) }
  const changeYear = (value: string | null) => { setDraftYear(value); setDraftTerm(null) }
  const applyFilter = () => { choose(semesters.find((item) => String(item.id) === selectedTerm)?.id ?? semesters.find((item) => String(item.academicYearId) === selectedYear)?.id ?? null) }
  const clearFilter = () => { choose(null) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CourseRow>[]>(() => [
    { id: 'Code', header: 'Code', accessorKey: 'courseCode', cell: ({ row }) => <Text weight="semibold">{row.original.courseCode}</Text> },
    { id: 'Title', header: 'Title', accessorKey: 'title' },
    { id: 'area', header: 'Area', accessorKey: 'areaName', enableSorting: false, cell: ({ row }) => <Badge tone="primary">{row.original.areaName}</Badge> },
    { id: 'credits', header: 'Credit Hours', accessorFn: (course) => creditsText(course.creditHours), enableSorting: false, meta: { align: 'center' } },
    { id: 'Faculty', header: 'Faculty', accessorFn: (course) => course.facultyName ?? '' },
    { id: 'enrolled', header: 'Enrolled', accessorKey: 'enrolled', enableSorting: false, meta: { align: 'center' } },
    {
      id: 'gradesEntered',
      header: 'Grades Entered',
      accessorFn: (course) => course.gradesEntered,
      enableSorting: false,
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
      enableSorting: false,
      accessorFn: (course) => (course.semesterStatus === SEMESTER_LOCKED ? 'Locked' : course.submitted ? 'Submitted' : 'In Progress'),
      cell: ({ row }) => {
        const course = row.original
        if (course.semesterStatus === SEMESTER_LOCKED) return <Badge tone="success" dot>Locked</Badge>
        return course.submitted ? <Badge tone="info" dot>Submitted</Badge> : <Badge tone="neutral" dot>In Progress</Badge>
      },
    },
    actionsColumn<CourseRow>((course) => {
      const closed = course.semesterStatus === SEMESTER_LOCKED
      return [
        { key: 'grades', id: 'menuItemEnterGrades', label: closed ? 'View Grades' : 'Enter Grades', icon: <Icon as={ClipboardList} />, onSelect: () => { void navigate(ACADEMICS_PATHS.grades, { state: { id: course.id } }) } },
        ...(canAdminister ? [
          { key: 'edit', id: 'menuItemEditCourse', label: 'Edit', icon: <Icon as={Pencil} />, disabled: closed, disabledReason: 'The Semester Is Locked.', onSelect: () => { setEditing(course); setCourseOpen(true) } },
          { key: 'enroll', id: 'menuItemEnrollSeminarians', label: 'Enroll Seminarians', icon: <Icon as={UserPlus} />, disabled: closed, disabledReason: 'The Semester Is Locked.', onSelect: () => { void navigate(ACADEMICS_PATHS.enroll, { state: { id: course.id } }) } },
        ] : []),
      ]
    }, (course) => course.courseCode),
  ], [navigate, canAdminister])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={pageTitle}
        actions={canAdminister ? (
          <>
            <Button id="btnSetUpSemester" variant="outline" startIcon={<Icon as={CalendarPlus} />} onClick={() => { setSemesterOpen(true) }}>Set Up Semester</Button>
            <Button id="btnAddCourse" startIcon={<Icon as={Plus} />} disabled={!semester || locked} onClick={() => { setEditing(null); setCourseOpen(true) }}>Add Course</Button>
            <Button id="btnLockSemester" variant="danger" startIcon={<Icon as={Lock} />} disabled={!semester || locked} onClick={() => { setLocking(semester ?? null) }}>Lock Semester</Button>
          </>
        ) : undefined}
      />
      <Show when={locked}>
        <Alert tone="info" title="Semester Locked">Grades can no longer change; the credits are totalled on the transcripts.</Alert>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblCourses"
        columns={columns}
        data={semester ? data?.items ?? [] : []}
        getRowId={(course) => String(course.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="courses"
        server={{ total: semester ? data?.totalCount ?? 0 : 0, state, onStateChange: setState }}
        filters={(
          <>
            <Select id="filterAcademicYear" label="Academic Year" placeholder="Select academic year" options={yearOptions(semesters)} value={selectedYear} onChange={changeYear} searchable={false} clearable={false} />
            <Select id="filterSemester" label="Semester" placeholder="Select semester" options={termOptions} value={selectedTerm} onChange={setDraftTerm} searchable={false} clearable={false} />
            <FilterButtons onFilter={applyFilter} onClear={clearFilter} />
            <Show when={semester}>
              <FilterAction flush>
                <Text size="sm" tone="muted">{semester ? semesterLabel(semester) : ''}</Text>
                {semester ? <Badge tone={semesterTone(semester.status)} dot>{semesterStatusLabel(semester.status)}</Badge> : null}
              </FilterAction>
            </Show>
          </>
        )}
        emptyTitle={semester ? 'No Courses' : 'No Semesters'}
        emptyDescription={!semester ? 'Set up the first semester.' : canAdminister ? 'Add the first course of this semester.' : 'You teach no course in this semester.'}
      />
      <CourseModal open={courseOpen} course={editing} semesterId={semester?.id ?? 0} lookups={lookups} onClose={() => { setCourseOpen(false) }} />
      <SemesterModal open={semesterOpen} lookups={lookups} onClose={() => { setSemesterOpen(false) }} onCreated={choose} />
      <LockSemesterModal semester={locking} onClose={() => { setLocking(null) }} />
    </Stack>
  )
  //#endregion
}

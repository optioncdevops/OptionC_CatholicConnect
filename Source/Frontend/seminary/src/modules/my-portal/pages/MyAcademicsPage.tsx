import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { ArrowLeft, GraduationCap, Printer } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Grid, PageHeader, Row, Show, Stack, StatCard, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, PrimaryCard, PrintableDocument, ProgressBar, SecondaryCard } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useMyAcademics } from '../hooks/useMyPortal'
import type { CompletedCourse, MyCurrentCourse } from '../types/MyPortal.types'
import { groupBySemester } from '../utils/myPortalUtils'

const PAGE_TITLE = 'My Academics'

/** His courses this semester (grades once posted), his completed courses by semester, his credit hours and the theology prerequisites. No GPA. */
export default function MyAcademicsPage() {
  //#region Hooks
  const { data, isLoading, error } = useMyAcademics()
  //#endregion

  //#region States
  const [printing, setPrinting] = useState(false)
  //#endregion

  //#region Functions
  const groups = useMemo(() => groupBySemester(data?.completed ?? []), [data])
  //#endregion

  //#region Columns
  const currentColumns = useMemo<ColumnDef<MyCurrentCourse>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'credits', header: 'Credits', accessorKey: 'credits', meta: { align: 'right' } },
    { id: 'faculty', header: 'Faculty', accessorKey: 'faculty' },
    { id: 'semester', header: 'Semester', accessorKey: 'semester' },
    { id: 'grade', header: 'Grade', accessorFn: (course) => course.grade ?? '', cell: ({ row }) => (row.original.grade ? <Badge tone="success">{row.original.grade}</Badge> : <Text tone="muted">Not Posted</Text>) },
  ], [])
  const completedColumns = useMemo<ColumnDef<CompletedCourse>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'area', header: 'Area', accessorKey: 'area' },
    { id: 'credits', header: 'Credits', accessorKey: 'credits', meta: { align: 'right' } },
    { id: 'grade', header: 'Grade', accessorKey: 'grade' },
  ], [])
  //#endregion

  //#region Render
  if (isLoading) return <PageSpinner />
  if (data && printing) {
    return (
      <PrintableDocument
        id="docMyTranscript"
        title="Completed Courses"
        letterhead={[data.seminary, 'Academic Record']}
        fields={[
          { label: 'Seminarian', value: data.name },
          { label: 'Sponsor', value: data.sponsor },
          { label: 'Philosophy Credits', value: intToText(data.credits.philosophy) },
          { label: 'Theology Credits', value: intToText(data.credits.theology) },
          { label: 'Total Credits', value: intToText(data.credits.total) },
        ]}
        tables={groups.map((group) => ({ id: `tblPrint${group.key}`, title: `${group.label} · ${intToText(group.credits)} Credits`, headers: ['Code', 'Title', 'Credits', 'Grade'], rows: group.courses.map((course) => [course.code, course.title, intToText(course.credits), course.grade]) }))}
        notes="Grades follow FERPA guidance; this copy is for the seminarian's own use."
        printButtonId="btnPrintMyTranscript"
        actions={<Button id="btnBackToAcademics" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { setPrinting(false) }}>Back</Button>}
      />
    )
  }
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button id="btnPrintTranscript" variant="outline" startIcon={<Icon as={Printer} />} disabled={!data} onClick={() => { setPrinting(true) }}>Print Transcript</Button>} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {data ? (
        <>
          <Grid cols={3}>
            <StatCard label="Philosophy Credits" value={intToText(data.credits.philosophy)} icon={<Icon as={GraduationCap} size="md" />} />
            <StatCard label="Theology Credits" value={intToText(data.credits.theology)} icon={<Icon as={GraduationCap} size="md" />} tone="info" />
            <StatCard label="Total Credits" value={intToText(data.credits.total)} icon={<Icon as={GraduationCap} size="md" />} tone="warning" />
          </Grid>
          <PrimaryCard id="cardPrerequisites" title="Theology Prerequisites" description="Needed before Configuration (the credits include those earned before the seminary).">
            <Stack gap={3}>
              <ProgressBar value={data.prerequisites.philosophy.have} max={data.prerequisites.philosophy.need} label={`Philosophy ${intToText(data.prerequisites.philosophy.have)} Of ${intToText(data.prerequisites.philosophy.need)}`} tone={data.prerequisites.philosophy.ok ? 'success' : 'warning'} />
              <ProgressBar value={data.prerequisites.theology.have} max={data.prerequisites.theology.need} label={`Undergraduate Theology ${intToText(data.prerequisites.theology.have)} Of ${intToText(data.prerequisites.theology.need)}`} tone={data.prerequisites.theology.ok ? 'success' : 'warning'} />
              <Row gap={2}>
                <Badge tone={data.prerequisites.ok ? 'success' : 'warning'} dot>{data.prerequisites.ok ? 'Prerequisites Met' : 'Prerequisites Not Met Yet'}</Badge>
              </Row>
            </Stack>
          </PrimaryCard>
          <PrimaryCard id="cardCurrentCourses" title="This Semester" flush>
            <DataTable id="tblMyCurrentCourses" columns={currentColumns} data={data.current} getRowId={(course) => String(course.id)} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Courses This Semester" />
          </PrimaryCard>
          <PrimaryCard id="cardCompletedCourses" title="Completed Courses" description="Courses with a passing grade in a locked semester.">
            <Show when={groups.length > 0} fallback={<Text tone="muted">No completed courses yet.</Text>}>
              <Stack gap={3}>
                {groups.map((group) => (
                  <SecondaryCard key={group.key} id={`cardSemester${group.key}`} title={group.label} actions={<Badge tone="primary">{intToText(group.credits)} Credits</Badge>}>
                    <DataTable id={`tblCompleted${group.key}`} columns={completedColumns} data={group.courses} getRowId={(course) => String(course.offeringId)} searchable={false} columnMenu={false} hidePrint level="tertiary" emptyTitle="No Courses" />
                  </SecondaryCard>
                ))}
              </Stack>
            </Show>
          </PrimaryCard>
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}

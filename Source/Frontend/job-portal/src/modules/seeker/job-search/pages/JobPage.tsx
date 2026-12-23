import { useMemo, useState } from 'react'
import { ArrowLeft, BookMarked, Check, CheckCheck, ExternalLink, Eye, FileDown, Send, Share2, Undo2 } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, Heading, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { CardLink, RowList, type RowListItem } from '@app/components/workspace'
import { Alert, Badge, Button, Icon, PageSpinner, PrimaryCard, RichTextView, SecondaryCard } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { joinFilled, toPascalCase } from '@app/utilities/valueConvert'
import { EmployerFacts } from '../components/EmployerFacts'
import { useJobDescriptionFile, useJobDetail, useMarkExternalApplied, useOpenExternalLink, useToggleSavedJob } from '../hooks/useJobSearch'
import {
  JOB_SEARCH_PATHS, applicationStatusName, applicationStatusTone, appliesOnWebsite, copyText, descriptionFileName, jobContactFacts, jobDescriptionParts, jobIdFromSearch, jobOverviewFacts, jobPagePath,
  jobShareLink, toEmployerState,
} from '../utils/jobSearchUtils'
import { JOB_SEARCH_HINTS, JOB_SEARCH_MESSAGES, isSafeExternalLink } from '../validators/JobSearch.validator'
import { JobCover } from './partials/JobCover'
import { LeaveJobPortalModal } from './partials/LeaveJobPortalModal'

const PAGE_TITLE = 'Job'

/**
 * The job page (`/job?id=12`, Job Seekers only). The job id is in the address so the link can be shared (PHASE.md D4-7); the link opens only for a seeker who
 * may see the job, anyone else gets the API's 404 text. Shows the job as posted, the employer (linking to the Employer page), the applicant count, Similar
 * Jobs, Save, Share (copies the link), the job-description file, the groups hint of a group-limited job (JP8) and the apply choice: Apply (Job Portal) or Apply On Website (records the click, shows the
 * host in "You Are Leaving Job Portal", opens the link in a new tab, then offers "I Applied"). Reading the page records Recently Viewed on the server.
 */
export default function JobPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { search } = useLocation()
  const id = jobIdFromSearch(search)
  const job = useJobDetail(id)
  const toggle = useToggleSavedJob()
  const openLink = useOpenExternalLink()
  const markApplied = useMarkExternalApplied()
  const { mutate: downloadFile, isPending: downloading } = useJobDescriptionFile()
  //#endregion

  //#region States
  const [externalUrl, setExternalUrl] = useState<string | null>(null)
  // Kept per job id, so opening a similar job (the same page, another id) starts afresh.
  const [linkOpenedFor, setLinkOpenedFor] = useState<number | null>(null)
  const [copiedFor, setCopiedFor] = useState<number | null>(null)
  const [shareLink, setShareLink] = useState<{ jobId: number; link: string } | null>(null)
  //#endregion

  //#region Functions
  const similarJobs = useMemo<RowListItem[]>(
    () => (job.data?.similarJobs ?? []).map((row) => ({
      id: String(row.id),
      primary: row.title,
      secondary: joinFilled([row.hiringName, row.location], ' · '),
      badge: row.employmentTypeName,
      action: <CardLink id={`lnkSimilarJob${String(row.id)}`} to={jobPagePath(row.id)} description={`View ${row.title}`} arrow>View</CardLink>,
    })),
    [job.data],
  )
  //#endregion

  //#region Handlers
  const toggleSaved = () => {
    if (!job.data) return
    toggle.mutate({ jobId: job.data.id, saved: !job.data.mine.isSaved }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const share = async () => {
    if (id === undefined) return
    const link = jobShareLink(globalThis.location.origin, id)
    const done = await copyText(link)
    setCopiedFor(done ? id : null)
    setShareLink(done ? null : { jobId: id, link })
  }

  const download = () => {
    if (!job.data) return
    const name = descriptionFileName(job.data.descriptionFileTitle)
    downloadFile(job.data.id, {
      onSuccess: (content) => { saveFile(content, name) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const applyOnWebsite = () => {
    if (!job.data) return
    openLink.mutate(job.data.id, {
      onSuccess: (result) => {
        if (isSafeExternalLink(result.data.url)) setExternalUrl(result.data.url)
        else notify.error(PAGE_TITLE, JOB_SEARCH_MESSAGES.externalLinkRefused)
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  // The link is opened only when it is an https address and the browser was asked for the tab; only then is "I Applied" offered.
  const continueToWebsite = (url: string) => {
    const opened = isSafeExternalLink(url) && openInNewTab(url)
    setExternalUrl(null)
    if (opened) setLinkOpenedFor(id ?? null)
    else notify.error(PAGE_TITLE, JOB_SEARCH_MESSAGES.externalLinkRefused)
  }

  const setApplied = (applied: boolean) => {
    if (!job.data) return
    markApplied.mutate({ jobId: job.data.id, applied }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  const back = <Button id="btnBackToFindJobs" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(JOB_SEARCH_PATHS.find) }}>Find Jobs</Button>
  if (id === undefined) return <Navigate to={JOB_SEARCH_PATHS.find} replace />
  if (job.isLoading) return <PageSpinner />
  if (job.error || !job.data) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={back} />
        <Alert tone="warning" title={PAGE_TITLE}>{errorMessage(job.error)}</Alert>
      </Stack>
    )
  }

  const detail = job.data
  const { mine } = detail
  const website = appliesOnWebsite(detail)
  const applied = mine.applicationId !== null
  const clicked = mine.externalClicked || linkOpenedFor === detail.id
  const copied = copiedFor === detail.id
  const link = shareLink?.jobId === detail.id ? shareLink.link : ''
  const contactFacts = jobContactFacts(detail)
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2} wrap>
            <Button id="btnSaveJob" variant={mine.isSaved ? 'primary' : 'outline'} startIcon={<Icon as={BookMarked} />} loading={toggle.isPending} aria-pressed={mine.isSaved} onClick={toggleSaved}>
              {mine.isSaved ? 'Saved' : 'Save'}
            </Button>
            <Button id="btnShareJob" variant="outline" startIcon={<Icon as={copied ? Check : Share2} />} onClick={() => { void share() }}>{copied ? 'Link Copied' : 'Share'}</Button>
            {back}
          </Row>
        }
      />
      <Show when={link}>
        <Alert tone="info" title="Share">{link}</Alert>
      </Show>
      <JobCover jobId={detail.id} title={detail.title} hasCover={detail.hasCover} />
      <PrimaryCard
        id="cardJobSummary"
        title={detail.title}
        description={detail.hiringName}
        actions={applied ? <Badge tone={applicationStatusTone(mine.applicationStatus)} dot>{applicationStatusName(mine.applicationStatus)}</Badge> : null}
        footer={
          <Row gap={2} wrap>
            <Show when={!website && !applied}>
              <Button id="btnApplyJob" variant="primary" startIcon={<Icon as={Send} />} onClick={() => { void navigate(JOB_SEARCH_PATHS.apply, { state: { jobId: detail.id } }) }}>Apply</Button>
            </Show>
            <Show when={applied}>
              <Button id="btnViewApplication" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { void navigate(JOB_SEARCH_PATHS.applicationDetails, { state: { id: mine.applicationId } }) }}>View Application</Button>
            </Show>
            <Show when={website}>
              <Button id="btnApplyOnWebsite" variant={clicked ? 'outline' : 'primary'} startIcon={<Icon as={ExternalLink} />} loading={openLink.isPending} onClick={applyOnWebsite}>Apply On Website</Button>
            </Show>
            <Show when={website && clicked && !mine.externalApplied}>
              <Button id="btnIAppliedOnWebsite" variant="success" startIcon={<Icon as={CheckCheck} />} loading={markApplied.isPending} onClick={() => { setApplied(true) }}>I Applied</Button>
            </Show>
            <Show when={website && mine.externalApplied}>
              <Button id="btnClearAppliedOnWebsite" variant="outline" startIcon={<Icon as={Undo2} />} loading={markApplied.isPending} onClick={() => { setApplied(false) }}>Clear I Applied</Button>
            </Show>
            <Show when={detail.descriptionFileTitle}>
              <Button id="btnDownloadJobDescription" variant="outline" startIcon={<Icon as={FileDown} />} loading={downloading} onClick={download}>Download Job Description</Button>
            </Show>
          </Row>
        }
      >
        <Stack gap={4}>
          <Grid cols={4}>
            {jobOverviewFacts(detail).map((fact) => (
              <Fact key={fact.key} id={`txtJob${toPascalCase(fact.key)}`} label={fact.label} value={fact.value} />
            ))}
          </Grid>
          <Show when={website && mine.externalApplied}>
            <Badge tone="success" dot>Applied On Website</Badge>
          </Show>
          <Show when={website && clicked && !mine.externalApplied}>
            <Alert id="txtAppliedOnWebsiteHint" tone="info">{JOB_SEARCH_HINTS.appliedOnWebsite}</Alert>
          </Show>
          <Show when={detail.limitedToGroups}>
            <Alert tone="info" title="Shown Only To Certain Groups">{JOB_SEARCH_HINTS.limitedToGroups}</Alert>
          </Show>
        </Stack>
      </PrimaryCard>
      <PrimaryCard id="cardJobDescription" title="Description">
        <Stack gap={4}>
          {jobDescriptionParts(detail).map((part) => (
            <SecondaryCard key={part.key} id={`cardJob${toPascalCase(part.key)}`} title={part.label}>
              <RichTextView id={`txtJob${toPascalCase(part.key)}Text`} value={part.value} />
            </SecondaryCard>
          ))}
        </Stack>
      </PrimaryCard>
      <PrimaryCard id="cardJobRequirements" title="Requirements">
        <Stack gap={4}>
          <Stack gap={2}>
            <Heading level={4}>Skills</Heading>
            <Show when={detail.skills.length > 0} fallback={<Text tone="subtle">-</Text>}>
              <Row gap={2} wrap>{detail.skills.map((skill) => <Badge key={skill.id} tone="primary">{skill.name}</Badge>)}</Row>
            </Show>
          </Stack>
          <Stack gap={2}>
            <Heading level={4}>Languages</Heading>
            <Show when={detail.languages.length > 0} fallback={<Text tone="subtle">-</Text>}>
              <Row gap={2} wrap>{detail.languages.map((language) => <Badge key={language} tone="neutral">{language}</Badge>)}</Row>
            </Show>
          </Stack>
          <Stack gap={2}>
            <Heading level={4}>Other Requirements</Heading>
            <Show when={detail.requirements.length > 0} fallback={<Text tone="subtle">-</Text>}>
              <Stack gap={1}>
                {detail.requirements.map((requirement, index) => (
                  <Text key={`${requirement}-${String(index)}`}>{`${String(index + 1)}. ${requirement}`}</Text>
                ))}
              </Stack>
            </Show>
          </Stack>
        </Stack>
      </PrimaryCard>
      <Show when={contactFacts.length > 0}>
        <PrimaryCard id="cardJobContact" title="Contact">
          <Grid cols={3}>
            {contactFacts.map((fact) => (
              <Fact key={fact.key} id={`txtJob${toPascalCase(fact.key)}`} label={fact.label} value={fact.value} />
            ))}
          </Grid>
        </PrimaryCard>
      </Show>
      <PrimaryCard
        id="cardJobEmployer"
        title={detail.employer.name}
        description="Employer"
        actions={<CardLink id="lnkJobEmployer" to={JOB_SEARCH_PATHS.employer} state={toEmployerState(detail.employer)} description={`View ${detail.employer.name}`} arrow>View Employer</CardLink>}
      >
        <EmployerFacts idPrefix="JobEmployer" employer={detail.employer} />
      </PrimaryCard>
      <Show when={similarJobs.length > 0}>
        <PrimaryCard id="cardSimilarJobs" title="Similar Jobs">
          <RowList id="rowSimilarJob" items={similarJobs} />
        </PrimaryCard>
      </Show>
      <LeaveJobPortalModal url={externalUrl} onContinue={continueToWebsite} onClose={() => { setExternalUrl(null) }} />
    </Stack>
  )
  //#endregion
}

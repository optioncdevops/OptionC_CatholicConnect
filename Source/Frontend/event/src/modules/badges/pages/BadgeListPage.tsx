import { useMemo, useState } from 'react'
import { ArrowLeftRight, Eye, Printer, Tags } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { NativeSelect, SegmentedControl } from '@app/components/form'
import { FilterAction, FilterBar, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { useBadgePeople, useBadgeTemplates, usePreviewBadge, usePrintBadges } from '../hooks/useBadges'
import type { BadgePerson, BadgeRoleFilter } from '../types/Badge.types'
import { BADGE_ROLE_FILTERS, badgeTemplatesPath, eventIdFromQuery, mergeSelection, openBadgeDocument, toBadgePeopleQuery, toBadgeTemplateOptions } from '../utils/badgeUtils'
import { BADGE_MESSAGES, BADGE_SELECTION_LIMITS, validateBadgeSelection } from '../validators/Badge.validator'
import { BadgeEventPicker } from './partials/BadgeEventPicker'

const PAGE_TITLE = 'Print Badges'

/**
 * Print Badges: the people of one event of the signed-in user's parish who can get a badge, the participants (the attendees) and the speakers. The event
 * comes from the address (`/badges?eventId=12`); without it the page shows the event picker. The people list is paged, searched (start of a name) and
 * sorted on the server (the column ids `name` and `role` are the sort keys the API whitelists) and filtered by role; the people chosen are kept by key across
 * pages (at most 200 per print). Preview Badge and Print Badges ask the API for the printable document and open it in a new tab, where the person uses the
 * browser's Print; a Completed event does not lock badges. Print Badges needs Write (the API refuses a Read Only role), Preview Badge does not.
 */
export default function BadgeListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/badges')
  const preview = usePreviewBadge()
  const print = usePrintBadges()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [roleFilter, setRoleFilter] = useState<BadgeRoleFilter>('all')
  const [templateText, setTemplateText] = useState<string | null>(null)
  const [selectedKeys, setSelectedKeys] = useState<string[]>([])
  const people = useBadgePeople(toBadgePeopleQuery(eventId, roleFilter, state))
  const templates = useBadgeTemplates(eventId ?? 0)
  //#endregion

  //#region Functions
  const templateOptions = useMemo(() => toBadgeTemplateOptions(templates.data?.items), [templates.data])
  const chosenTemplate = templateText ?? idToText(templates.data?.items[0]?.id)
  const templateId = toPositiveInt(chosenTemplate)
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_TABLE_STATE)
    setSelectedKeys([])
    setTemplateText(null)
    setParams({ eventId: String(id) })
  }

  const chooseAnotherEvent = () => {
    setSelectedKeys([])
    setParams({})
  }

  const changeRole = (filter: BadgeRoleFilter) => {
    setRoleFilter(filter)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const changeSelection = (rows: BadgePerson[]) => {
    setSelectedKeys((current) => mergeSelection(current, people.data?.items ?? [], rows))
  }

  const previewBadge = () => {
    if (eventId === undefined) return
    if (templateId === undefined) { notify.warning(PAGE_TITLE, BADGE_MESSAGES.templateRequired); return }
    preview.mutate({ eventId, templateId }, {
      onSuccess: openBadgeDocument,
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const printBadges = () => {
    if (eventId === undefined) return
    if (templateId === undefined) { notify.warning(PAGE_TITLE, BADGE_MESSAGES.templateRequired); return }
    const problem = validateBadgeSelection(selectedKeys.length)
    if (problem) { notify.warning(PAGE_TITLE, problem); return }
    print.mutate({ eventId, templateId, keys: selectedKeys }, {
      onSuccess: openBadgeDocument,
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<BadgePerson>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-', enableSorting: false },
    { id: 'role', header: 'Role', accessorKey: 'role' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu
              id="menuBadgeMore"
              items={[
                { key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: chooseAnotherEvent },
                { key: 'templates', id: 'menuItemBadgeTemplates', label: 'Badge Templates', icon: <Icon as={Tags} />, onSelect: () => { void navigate(badgeTemplatesPath(eventId ?? 0)) } },
              ]}
            />
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <BadgeEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={people.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(people.error)}</Alert>
        </Show>
        <Show when={templates.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(templates.error)}</Alert>
        </Show>
        <Show when={people.data}>
          <EventBand id="txtBadgeEventName" eventId={eventId} name={people.data?.eventName} />
        </Show>
        <PrimaryCard title="Badge Options" description={`Choose a template, then select up to ${String(BADGE_SELECTION_LIMITS.maxPeople)} people to print.`}>
          <Stack gap={4}>
            <NativeSelect
              id="ddlBadgeTemplate"
              label="Badge Template"
              placeholder="Select badge template"
              options={templateOptions}
              value={chosenTemplate}
              onChange={(e) => { setTemplateText(e.target.value) }}
            />
            <Row gap={3} wrap>
              <Button id="btnPreviewBadge" variant="outline" startIcon={<Icon as={Eye} />} loading={preview.isPending} onClick={previewBadge}>Preview Badge In New Tab</Button>
              <Show when={access.canWrite}>
                <Button id="btnPrintBadges" startIcon={<Icon as={Printer} />} loading={print.isPending} onClick={printBadges}>Print Badges</Button>
              </Show>
            </Row>
          </Stack>
        </PrimaryCard>
        <FilterBar>
          <SegmentedControl id="filterBadgeRole" label="Role" options={BADGE_ROLE_FILTERS} value={roleFilter} onChange={changeRole} />
          <FilterAction>
            <Text id="txtBadgeSelectedCount" tone="muted">{`${String(selectedKeys.length)} Selected`}</Text>
          </FilterAction>
        </FilterBar>
        <DataTable
          id="tblBadgePeople"
          columns={columns}
          data={people.data?.items ?? []}
          getRowId={(row) => row.key}
          loading={people.isLoading || people.isFetching}
          selectable
          onSelectionChange={changeSelection}
          searchPlaceholder="Search By Name"
          emptyTitle="No People Found"
          emptyDescription="Try a different search or role. Participants are the attendees of the event."
          server={{ total: people.data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
    </Stack>
  )
  //#endregion
}

import { CalendarDays, FileText, Info, ListChecks, Megaphone, Plus, Search, Settings } from '@app/components/icons/fontAwesome'
import type { AIPromptCategory } from '../types/AIAssistant.types'

/** The line under the title of the panel: what the assistant is for in this portal. */
export const AI_ASSISTANT_SUBTITLE = 'Your intelligent assistant for Diocese Administration'

/**
 * The suggested questions of the DIOCESE portal: the cards of the welcome view (a card sends its first prompt) and the Prompts tab. Every question names a page, a form or a report that the
 * Diocese portal has (`scripts/ai-knowledge/snapshots/diocese.json`, `.claude/architecture/Diocese/pages.md`), so the assistant can answer it from the published knowledge catalog.
 * Some questions ask for the data itself (the Bishop's message, birthdays, counts): the assistant answers them from read-only data tools, only when the user's role may read the same page, so they work with or without a catalog page.
 * A question never names a page that only the Parish portal has. When a page of the portal is renamed or removed, change the question that names it. The assistant writes nothing by itself:
 * a "how do I add" question asks for the steps, a "create" or "add" request (listed below) asks it to PREPARE the change, which is saved only after the person approves the card it shows (when the staff switched that on, and only for a role that may
 * make the change; otherwise it explains the steps), and a "report" question asks how to open or print one.
 */
export const AI_PROMPT_CATEGORIES: readonly AIPromptCategory[] = [
  {
    key: 'find',
    title: 'Find Information',
    description: 'Look up parishes, clergy and schools.',
    icon: Search,
    tone: 'info',
    prompts: [
      'Where can I find the list of parishes in the diocese?',
      'How do I find a priest in the Parish Clergy directory?',
      'Where can I see the vicariates of the diocese?',
      'How do I search for a seminarian in the directory?',
      'Where can I look up a Catholic school?',
      "Give me the Bishop's message.",
      'Who has a birthday this month?',
      'How many parishes are in the diocese?',
    ],
  },
  {
    key: 'create',
    title: 'Create A Record',
    description: 'Learn how to add parishes, priests and more.',
    icon: Plus,
    tone: 'success',
    prompts: [
      'How do I add a new parish to the diocese?',
      'Create an announcement about the Christmas Mass schedule.',
      'Add a new vicariate to the diocese.',
      'Create a new commission called Commission for Liturgy and Worship, established on 01/15/2015.',
      'Add members to an existing commission.',
      'How do I add a priest to the Parish Clergy directory?',
      'How do I add a vicariate?',
      'How do I add an institution?',
      'How do I add a staff member to the Staff Directory?',
    ],
  },
  {
    key: 'report',
    title: 'Generate Report',
    description: 'Open, print or create diocese reports.',
    icon: FileText,
    tone: 'warning',
    prompts: [
      'How do I open the Parish Details report?',
      'How do I print the Pastor Transfer report?',
      'How do I run the Congregation Report?',
      'How do I create a custom report?',
      'Where can I find the sacramental reports?',
    ],
  },
  {
    key: 'help',
    title: 'Get Help',
    description: 'Get step-by-step help with Catholic Connect.',
    icon: Info,
    tone: 'primary',
    prompts: [
      'How do I change my password?',
      'How do I update my profile?',
      'What can I do on the Dashboard?',
    ],
  },
  {
    key: 'liturgy',
    title: 'Liturgy And Calendar',
    description: 'Find calendars, events and training dates.',
    icon: CalendarDays,
    tone: 'gold',
    prompts: [
      'How do I view the diocese calendar?',
      'How do I add a diocese event?',
      'Where can I see the details of an event?',
      'How do I add a training event?',
    ],
  },
  {
    key: 'communications',
    title: 'Communications',
    description: 'Announcements, circulars and newsletters.',
    icon: Megaphone,
    tone: 'danger',
    prompts: [
      'How do I post an announcement?',
      'How do I create a circular?',
      'How do I write a newsletter?',
      'How do I create a notification?',
      "Where do I update the Bishop's Message?",
    ],
  },
  {
    key: 'administration',
    title: 'Administration',
    description: 'Manage users, settings, files and requests.',
    icon: Settings,
    tone: 'info',
    prompts: [
      'How do I manage user rights?',
      'How do I change the general settings?',
      'How do I update the diocese profile?',
      'How do I add a file to the File Library?',
      'How do I create a data request?',
    ],
  },
  {
    key: 'summarize',
    title: 'Summarize',
    description: 'Get a quick overview of a page or a task.',
    icon: ListChecks,
    tone: 'primary',
    prompts: [
      'Summarize what I can do on the Parish page.',
      'Give me an overview of the Ministries menu.',
      'Summarize the steps to add a new parish.',
      'Summarize how data requests work.',
      'Summarize the reports I can run.',
    ],
  },
]

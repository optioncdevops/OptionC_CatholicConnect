import { CalendarDays, FileText, Info, ListChecks, Megaphone, Plus, Search, Settings } from '@app/components/icons/fontAwesome'
import type { AIPromptCategory } from '../types/AIAssistant.types'

/** The line under the title of the panel: what the assistant is for in this portal. */
export const AI_ASSISTANT_SUBTITLE = 'Your intelligent assistant for Parish Administration'

/**
 * The suggested questions of the PARISH portal: the cards of the welcome view (a card sends its first prompt) and the Prompts tab. Every question names a page, a form or a report that the
 * Parish portal has (`scripts/ai-knowledge/snapshots/parish.json`, `.claude/architecture/Parish/pages.md`), so the assistant can answer it from the published knowledge catalog.
 * Some questions ask for the data itself (birthdays, the Mass schedule, counts): the assistant answers them from read-only data tools, only when the user's role may read the same page, so they work with or without a catalog page.
 * A question never names a page that only the Diocese portal has. When a page of the portal is renamed or removed, change the question that names it. The assistant writes nothing by itself:
 * a "how do I add" question asks for the steps, a "create" or "add" request (listed below) asks it to PREPARE the change, which is saved only after the person approves the card it shows (when the staff switched that on, and only for a role that may
 * make the change; otherwise it explains the steps), and a "report" question asks how to open or print one.
 */
export const AI_PROMPT_CATEGORIES: readonly AIPromptCategory[] = [
  {
    key: 'find',
    title: 'Find Information',
    description: 'Look up families, members and schedules.',
    icon: Search,
    tone: 'info',
    prompts: [
      'How do I find a family in the Families list?',
      'Where can I search for a parish member?',
      'Where can I see the Mass schedule?',
      'What does the Parish 360 View show?',
      'Where do I find the staff list?',
      'Who has a birthday this month?',
      'What is the Mass schedule of the parish?',
      'How many families and members does the parish have?',
      'How many new families joined this year?',
      'How many men, women and children are in the parish?',
    ],
  },
  {
    key: 'create',
    title: 'Create A Record',
    description: 'Learn how to add families, members and records.',
    icon: Plus,
    tone: 'success',
    prompts: [
      'How do I add a new family?',
      'Create an announcement about the parish picnic.',
      'How do I add a parish member?',
      'How do I add a baptism record?',
      'How do I add a Mass request?',
      'How do I add a staff member?',
    ],
  },
  {
    key: 'report',
    title: 'Generate Report',
    description: 'Print reports, certificates and labels.',
    icon: FileText,
    tone: 'warning',
    prompts: [
      'How do I print a baptism certificate?',
      'How do I print mailing labels?',
      'How do I run the birthday report?',
      'How do I print the member directory?',
      'Where can I see family statistics?',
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
      'How do I import families from a file?',
    ],
  },
  {
    key: 'liturgy',
    title: 'Liturgy And Calendar',
    description: 'Liturgy calendar, readings and Mass times.',
    icon: CalendarDays,
    tone: 'gold',
    prompts: [
      'Where can I see the parish calendar?',
      'How do I add a daily reading?',
      'How do I change the Mass schedule?',
      'How do I create a worship service?',
      'How do I add a song to the Song Library?',
    ],
  },
  {
    key: 'communications',
    title: 'Communications',
    description: 'Announcements, newsletters and parish news.',
    icon: Megaphone,
    tone: 'danger',
    prompts: [
      'How do I post an announcement?',
      'How do I create a newsletter?',
      'How do I add a news item?',
      'Where do I update the Pastor Message?',
      'How do I add a connect card?',
    ],
  },
  {
    key: 'administration',
    title: 'Administration',
    description: 'Manage users, settings and archived records.',
    icon: Settings,
    tone: 'info',
    prompts: [
      'How do I manage user rights?',
      'How do I change the general settings?',
      'How do I set up the report settings?',
      'How do I import staff from a file?',
      'Where can I see archived members?',
    ],
  },
  {
    key: 'summarize',
    title: 'Summarize',
    description: 'Get a quick overview of a page or a task.',
    icon: ListChecks,
    tone: 'primary',
    prompts: [
      'Summarize what I can do on the Families page.',
      'Give me an overview of the Sacramental Records.',
      'Summarize the reports I can run for members.',
      'Summarize how the Mass schedule is managed.',
      'Summarize what the Virtual Store offers.',
    ],
  },
]

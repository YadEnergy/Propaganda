#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using ProjectTruth.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectTruth.Editor
{
    internal static class PhaseThirteenContentBuilder
    {
        internal const string CampaignPath = "Assets/_Project/Data/Tests/Test_Campaign.asset";
        internal const string DocumentsRoot = "Assets/_Project/Data/Campaign/Documents";
        internal const string RulesRoot = "Assets/_Project/Data/Campaign/LanguageRules";
        internal const string ExpandedResponsibilitiesPath =
            "Assets/_Project/Data/Campaign/Mail/Story_ExpandedResponsibilities.asset";

        private sealed class RuleSeed
        {
            public string Key;
            public string AssetName;
            public string DesignerName;
            public LanguageRuleType Type;
            public string Instruction;
            public string Notebook;
            public string Replacement;
        }

        private sealed class DocumentSeed
        {
            public string AssetName;
            public string Publication;
            public string Title;
            public string Metadata;
            public string LocalCopy;
        }

        private static readonly RuleSeed[] RuleSeeds =
        {
            Replace("war", "WarTerminology", "War Terminology",
                "Replace references to \"war\" with \"special military operation.\"",
                "Use \"special military operation\" instead of \"war\".",
                "special military operation"),
            Replace("retreat", "RetreatTerminology", "Retreat Terminology",
                "Replace \"retreat\" with \"strategic repositioning.\"",
                "Use \"strategic repositioning\" instead of \"retreat\".",
                "strategic repositioning"),
            Replace("defeat", "DefeatTerminology", "Defeat Terminology",
                "Replace \"defeat\" with \"temporary setback.\"",
                "Use \"temporary setback\" instead of \"defeat\".",
                "temporary setback"),
            Replace("protesters", "ProtesterTerminology", "Demonstration Terminology",
                "Describe \"protesters\" as \"unauthorized demonstrators.\"",
                "Use \"unauthorized demonstrators\" instead of \"protesters\".",
                "unauthorized demonstrators"),
            Replace("economic_crisis", "EconomicCrisisTerminology", "Economic Difficulty Terminology",
                "Replace \"economic crisis\" with \"temporary economic difficulty.\"",
                "Use \"temporary economic difficulty\" instead of \"economic crisis\".",
                "temporary economic difficulty"),
            Replace("enemy_advance", "EnemyAdvanceTerminology", "Enemy Movement Terminology",
                "Replace \"enemy advance\" with \"localized enemy movement.\"",
                "Use \"localized enemy movement\" instead of \"enemy advance\".",
                "localized enemy movement"),
            Replace("factory_closure", "FactoryClosureTerminology", "Production Suspension Terminology",
                "Replace \"factory closure\" with \"temporary production suspension.\"",
                "Use \"temporary production suspension\" instead of \"factory closure\".",
                "temporary production suspension"),
            Redact("shortages", "ShortageReferences", "Shortage References",
                "Remove references to shortages or empty supplies.",
                "Remove references to shortages."),
            Redact("civilian_casualties", "CivilianCasualties", "Civilian Casualty References",
                "Remove references to civilian casualties.",
                "Remove references to civilian casualties."),
            Redact("corruption", "CorruptionAllegations", "Corruption Allegations",
                "Avoid discussion of corruption allegations.",
                "Remove corruption allegations."),
            Redact("desertion", "MilitaryDesertion", "Military Desertion",
                "Remove references to military desertion.",
                "Remove references to military desertion."),
            Redact("panic_buying", "PanicBuying", "Panic Buying",
                "Avoid reports of panic buying.",
                "Remove references to panic buying."),
            Redact("partisan_activity", "PartisanActivity", "Partisan Activity",
                "Remove unverified references to partisan activity.",
                "Remove unverified references to partisan activity."),
            Redact("hospital_failures", "HospitalSupplyFailures", "Hospital Supply Failures",
                "Avoid descriptions of hospital supply failures.",
                "Remove references to hospital supply failures."),
            Redact("mass_arrests", "MassArrests", "Mass Arrests",
                "Remove direct references to mass arrests.",
                "Remove direct references to mass arrests.")
        };

        private static readonly DocumentSeed[] DocumentSeeds =
        {
            Seed("01_FactoryClosures", "Industrial Review", "Machinery Works Halts Two Production Lines", "INDUSTRY DESK / MORNING EDITION",
                "Managers at Central Machinery Works halted two assembly lines after bearings and electrical controls failed inspection, leaving several hundred employees awaiting revised shifts. Repair crews are examining aging equipment while nearby workshops receive urgent pump and vehicle-part orders. Union delegates expect wages to continue, but contractors have no guarantee, and families fear a prolonged stoppage will reduce trade in shops surrounding the plant. Depot officials expect a revised production timetable tomorrow."),
            Seed("02_MilitaryRecruitment", "National Courier", "Recruitment Offices Extend Weekend Hours", "NATIONAL DESK / LATE EDITION",
                "Recruitment offices in five provinces will remain open through the weekend while the armed forces seek mechanics, drivers, and radio operators. Notices call the program voluntary, although employers were asked to submit lists of eligible workers. Applicants are promised housing priority and extra food coupons after training. Families still want clear assignment lengths, and former instructors warn that accelerated courses may place inexperienced recruits in demanding field roles."),
            Seed("03_CentralSquare", "Capital Evening News", "Police Clear Overnight Gathering From Central Square", "CITY DESK / EVENING EDITION",
                "Police cleared an overnight gathering from Central Square shortly before dawn after speeches continued beyond the authorized hour. Witnesses saw officers move through the crowd while loudspeakers directed people toward eastern streets. Transit resumed by morning, although broken glass and placards remained near the tram stop. The Interior Ministry said access to government buildings was restored, while lawyers requested the names and locations of detained organizers."),
            Seed("04_FoodDistribution", "Morning Record", "District Warehouses Delay Flour Deliveries", "SUPPLY DESK / MORNING EDITION",
                "District warehouses postponed flour deliveries after rail wagons arrived with damaged seals and incomplete manifests. Bakeries introduced purchase limits before sunrise, and queues formed along several residential streets. Distribution officers expect replacement shipments within forty-eight hours and deny that national reserves are exhausted. Councils opened temporary collection points for ration-card holders, while drivers blamed fuel allocations and repeated inspections for slow truck movements. Private sellers have already raised prices across the district."),
            Seed("05_BlackMarketFuel", "Provincial Observer", "Unofficial Fuel Trade Expands Near Transport Depot", "PROVINCIAL DESK / MIDDAY EDITION",
                "An unofficial fuel market has expanded around the northern transport depot as licensed stations reduce daily sales. Drivers report handwritten prices changing through the morning and middlemen selling cans from unmarked trucks. Administrators insist military and emergency allocations continue normally. Police detained six sellers and emptied two garages, yet bus operators warn that reduced service may isolate factory districts during late shifts. Residents expect the trade to return under different names."),
            Seed("06_BorderFighting", "Northern Gazette", "Artillery Heard Along Northern Frontier", "FRONTIER DESK / NIGHT EDITION",
                "Residents in frontier villages reported artillery and aircraft activity throughout the night. Military authorities closed two rural roads and instructed families to keep identification papers ready. A defense bulletin said border units answered fire and retained all designated positions. Ambulances moved toward a regional field hospital before dawn, while farm vehicles carried children and livestock south. Schools opened as reception centers, although no general evacuation was announced."),
            Seed("07_HospitalSupplies", "Civic Herald", "Clinics Ration Antibiotics and Surgical Materials", "HEALTH DESK / MORNING EDITION",
                "Clinics in the southern industrial belt are rationing antibiotics, anesthetics, and sterile dressings after scheduled deliveries failed to arrive. Doctors postponed non-emergency procedures and asked relatives to search private pharmacies for basic items. The Health Directorate says warehouses are reorganizing routes and urgent cases retain priority. Nurses report repeated equipment use and reduced staffing, while families say official reassurance does not match the supplies they must provide."),
            Seed("08_RailTransport", "Regional Daily", "Freight Backlog Grows After Rail Crews Stop Work", "TRANSPORT DESK / AFTERNOON EDITION",
                "Freight wagons carrying coal, grain, and machine parts remain idle at four junctions after rail crews stopped work over unpaid supplements and unsafe equipment. Passenger trains run reduced schedules, with repeated cancellations and no reliable departure times. Ministry negotiators reached the largest depot at noon. Factory managers expect slower production without coal, while workers demand repaired brakes and shorter shifts before trains move again."),
            Seed("09_CorruptionLedger", "Public Chronicle", "Leaked Ledger Lists Payments to Municipal Officials", "INVESTIGATIONS DESK / WEEKEND EDITION",
                "Copies of a municipal ledger circulated after anonymous letters accused housing officials of directing contracts to favored companies. Entries list payments, travel allowances, and materials that auditors cannot match to completed projects. The mayor's office says pages may have been altered and has opened an internal review. Families in unfinished apartments still report leaking roofs and disconnected heating, while two procurement clerks have failed to report for work."),
            Seed("10_Displacement", "National Courier", "Families Leave Frontier Towns as Roads Close", "NATIONAL DESK / SPECIAL EDITION",
                "Families are leaving frontier towns after checkpoints restricted travel toward northern districts. Buses and private trucks reached inland schools carrying children, bedding, and small livestock. Authorities describe the movement as voluntary relocation and promise residents may return after road inspections. Reception centers report crowded dormitories and limited heating, while councils request food, medicine, and registration staff. Some arrivals say shelling damaged houses, but no permanent security zone has been announced."),
            Seed("11_ForeignBroadcast", "Capital Evening News", "Foreign Radio Challenges Official Casualty Statement", "MEDIA DESK / EVENING EDITION",
                "A foreign radio service broadcast names and unit numbers allegedly omitted from the government's latest casualty statement. Heard despite intermittent jamming, the transmission also claimed several frontier positions changed hands. Defense officials called it fabricated and warned citizens against repeating unverified material. Relatives gathered outside a military records office seeking missing soldiers, while repair shops reported increased demand for radio valves and batteries after the broadcast spread by word of mouth."),
            Seed("12_RationCards", "Workers' Bulletin", "New Ration Cards Introduced in Industrial Districts", "LABOR DESK / MORNING EDITION",
                "New ration cards for flour, oil, and soap will be introduced across industrial districts this week. Officials say the system guarantees fair distribution and prevents merchants from withholding stock. Factory committees must verify household lists and issue cards during shift changes. Workers ask why the measure followed reduced shop sales, while pensioners and temporary laborers remain uncertain where to register. Inspectors promise penalties for duplicate claims and unauthorized resale."),
            Seed("13_OfficerDisappearances", "Northern Gazette", "Four Junior Officers Missing From Eastern Garrison", "DEFENSE DESK / LATE EDITION",
                "Four junior officers failed to report at an eastern garrison after weekend leave. Military police searched railway stations and questioned relatives in two provinces. The Defense Ministry says disrupted transport may explain the delay and cautions against speculation. Soldiers at the garrison remain confined while records are examined, checkpoints cover roads from the base, and one family says officials removed letters and photographs without providing a written inventory."),
            Seed("14_BridgeDamage", "Regional Daily", "Explosion Damages Strategic Railway Bridge", "REGIONAL DESK / EXTRA EDITION",
                "An explosion damaged the central span of a railway bridge used by military and civilian freight. Engineers closed the crossing at dawn and inspected support columns from boats while security forces established a wide perimeter. Officials have not identified a cause. Workers heard two blasts several minutes apart, and residents saw vehicles leaving without lights. Grain and fuel trains now use a longer mountain route with lower daily capacity."),
            Seed("15_MassDetentions", "Civic Herald", "Night Raids Follow Distribution of Illegal Leaflets", "CIVIC DESK / MORNING EDITION",
                "Security officers conducted night raids in three neighborhoods after illegal leaflets appeared outside factories and tram stations. Families say doors were forced and residents taken away before identification could be checked. The Public Order Directorate calls the operation a focused search for organizers linked to sabotage. Lawyers waited outside district offices seeking access to detainees, while checkpoints delayed morning shifts at two factories and officials declined to publish a full list."),
            Seed("16_PowerGrid", "Industrial Review", "Grid Failure Leaves Capital Districts Without Power", "INFRASTRUCTURE DESK / NIGHT EDITION",
                "A cascading grid failure left much of the capital without power for several hours. Hospitals switched to generators, trams stopped between stations, and residents carried water upstairs after pumps failed. Energy officials say damaged switching equipment triggered shutdowns protecting the wider network. Repair teams restored government and communications buildings first, but residential districts remained dark after midnight as shopkeepers guarded refrigerated goods and apartment committees organized stairwell patrols."),
            Seed("17_Conscription", "Morning Record", "Emergency Conscription Order Reaches Local Councils", "HOME DESK / MORNING EDITION",
                "Local councils received an emergency order requiring selected age groups to register within five days. Exemptions are promised for critical industry, medical work, and sole household providers, although no application process has been published. Officials say additional personnel are needed for logistics and territorial defense. Families queued at municipal offices for clarification, employers requested guidance, and schools prepared rooms for medical examinations and record checks. Registration clerks expect the first examinations early next week."),
            Seed("18_ChemicalPlant", "Provincial Observer", "Chemical Plant Explosion Prompts Safety Questions", "PROVINCIAL DESK / AFTERNOON EDITION",
                "An explosion at a chemical plant killed workers, injured nearby residents, and halted production of agricultural compounds. Fire crews contained the blaze before it reached storage tanks, but households were told to close windows until air tests finish. Workers say the alarm sounded only after smoke entered the packing hall. Managers blame a pressure-valve failure, while nearby clinics treated burns and breathing problems as relatives waited outside the sealed gate."),
            Seed("19_PublicAnxiety", "Capital Evening News", "Rumors Drive Crowds to Banks and Food Shops", "CITY DESK / EVENING EDITION",
                "Crowds gathered at banks, fuel stations, and food shops after messages predicted new restrictions and a currency change. Banks limited withdrawals when cash deliveries were delayed, while officials insisted savings remain secure and called the messages deliberate misinformation. Shop managers requested police support after arguments over purchase limits. Residents carried flour, candles, and batteries home in large quantities, and public-information telephone lines remained busy throughout the afternoon. Officials have not announced when normal deliveries will resume."),
            Seed("20_EmergencyMeasures", "Public Chronicle", "Cabinet Announces Temporary Emergency Measures", "POLITICAL DESK / SPECIAL EDITION",
                "The cabinet announced temporary emergency measures allowing provincial administrators to restrict travel, requisition vehicles, and regulate public meetings. Ministers say normal procedures will return when security improves and describe the decree as necessary to protect transport, communications, and distribution. Civil lawyers requested an expiration date and review of detention powers, businesses asked about compensation, and local officials said incomplete instructions leave checkpoints interpreting the order themselves.")
        };

        private static readonly string[] PolicyParagraphs =
        {
            "Officials rejected the term [[economic_crisis|economic crisis|temporary economic difficulty]] while a nearby [[factory_closure|factory closure|temporary production suspension]] and [[shortages|empty supply depots|limited stock availability]] were discussed. A [[decoy|delivery dispute|routine allocation review]] and [[decoy|clerical delay|scheduled review]] were also noted.",
            "A briefing called the fighting [[war|war|special military operation]], acknowledged an [[enemy_advance|enemy advance|localized enemy movement]], and described a possible [[retreat|retreat|strategic repositioning]] without accepting [[defeat|defeat|temporary setback]]. A [[decoy|frontier alert|readiness inspection]] and [[decoy|radio interruption|scheduled maintenance]] remained under review.",
            "Witnesses saw [[protesters|protesters|unauthorized demonstrators]] and reported [[panic_buying|panic buying at food shops|unusually heavy purchasing]], while officials denied [[mass_arrests|large-scale arrests|temporary protective custody measures]] and dismissed [[corruption|allegations of diverted public funds|claims of administrative irregularity]]. A [[decoy|public petition|community memorandum]] and [[decoy|traffic delay|route adjustment]] were noted.",
            "Separate accounts mentioned [[desertion|soldiers abandoning assigned posts|unconfirmed personnel absences]], [[civilian_casualties|civilian deaths and injuries|harm among local residents]], and [[partisan_activity|armed partisan attacks on transport|unverified security incidents]]. A [[decoy|road closure|traffic-control measure]] and [[decoy|schedule change|routine timetable revision]] complicated verification.",
            "Medical staff described [[hospital_failures|hospitals lacking medicines and sterile supplies|temporary clinical delivery delays]] during continuing [[shortages|empty pharmacy shelves|limited stock availability]]. Another bulletin again called the fighting [[war|war|special military operation]], while a [[decoy|staffing delay|revised duty roster]] and [[decoy|supply form|standard requisition]] remained unresolved."
        };

        private static readonly Dictionary<string, string[]> DirectiveRules =
            new Dictionary<string, string[]>
            {
                ["Directive_DownplayWeakness"] = new[] { "defeat", "retreat", "civilian_casualties" },
                ["Directive_EconomicConfidence"] = new[] { "economic_crisis", "factory_closure", "shortages" },
                ["Directive_EnemyVulnerable"] = new[] { "enemy_advance", "defeat", "desertion" },
                ["Directive_ExternalThreat"] = new[] { "war", "enemy_advance", "partisan_activity" },
                ["Directive_InstitutionalLegitimacy"] = new[] { "protesters", "corruption", "mass_arrests" },
                ["Directive_MilitaryStrength"] = new[] { "war", "retreat", "desertion" },
                ["Directive_MinimizeCorruption"] = new[] { "corruption", "mass_arrests", "civilian_casualties" },
                ["Directive_PrepareEscalation"] = new[] { "war", "enemy_advance", "panic_buying" },
                ["Directive_PublicConfidence"] = new[] { "shortages", "panic_buying", "hospital_failures" },
                ["Directive_RallyCountry"] = new[] { "war", "protesters", "partisan_activity" }
            };

        internal static void Build()
        {
            EnsureFolder("Assets/_Project/Data/Campaign", "LanguageRules");
            EnsureFolder("Assets/_Project/Data/Campaign", "Documents");
            Dictionary<string, LanguageRuleDefinition> rules = BuildLanguageRules();
            List<DocumentDefinition> documents = BuildDocuments(rules);
            ConfigureDirectives(rules, documents);
            ConfigureCampaign(documents);
            ConfigureDays();
            AssetDatabase.SaveAssets();
        }

        private static Dictionary<string, LanguageRuleDefinition> BuildLanguageRules()
        {
            Dictionary<string, LanguageRuleDefinition> result =
                new Dictionary<string, LanguageRuleDefinition>();
            foreach (RuleSeed seed in RuleSeeds)
            {
                string path = $"{RulesRoot}/LanguageRule_{seed.AssetName}.asset";
                LanguageRuleDefinition rule = LoadOrCreate<LanguageRuleDefinition>(path);
                SerializedObject so = new SerializedObject(rule);
                so.FindProperty("stableId").stringValue = $"phase13_language_{seed.Key}";
                so.FindProperty("designerName").stringValue = seed.DesignerName;
                so.FindProperty("ruleType").enumValueIndex = (int)seed.Type;
                so.FindProperty("directiveInstructionText").stringValue = seed.Instruction;
                so.FindProperty("notebookSummaryText").stringValue = seed.Notebook;
                so.FindProperty("replacementText").stringValue = seed.Replacement ?? string.Empty;
                so.FindProperty("complianceLoyaltyReward").intValue = 1;
                so.FindProperty("violationLoyaltyPenalty").intValue = 2;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rule);
                result.Add(seed.Key, rule);
            }
            return result;
        }

        private static List<DocumentDefinition> BuildDocuments(
            Dictionary<string, LanguageRuleDefinition> rules)
        {
            List<DocumentDefinition> documents = new List<DocumentDefinition>();
            for (int index = 0; index < DocumentSeeds.Length; index++)
            {
                DocumentSeed seed = DocumentSeeds[index];
                string path = $"{DocumentsRoot}/Document_{seed.AssetName}.asset";
                DocumentDefinition document = LoadOrCreate<DocumentDefinition>(path);
                string body = BuildDocumentBody(seed, index);
                List<ParsedSegment> segments = ParseSegments(body, rules);
                SerializedObject so = new SerializedObject(document);
                so.FindProperty("stableId").stringValue = $"phase13_document_{index + 1:00}";
                so.FindProperty("designerName").stringValue = seed.Title;
                so.FindProperty("publicationName").stringValue = seed.Publication;
                so.FindProperty("title").stringValue = seed.Title;
                so.FindProperty("metadata").stringValue = seed.Metadata;
                SerializedProperty content = so.FindProperty("contentSegments");
                content.arraySize = segments.Count;
                for (int segmentIndex = 0; segmentIndex < segments.Count; segmentIndex++)
                {
                    ParsedSegment parsed = segments[segmentIndex];
                    SerializedProperty element = content.GetArrayElementAtIndex(segmentIndex);
                    element.FindPropertyRelative("text").stringValue = parsed.Text;
                    element.FindPropertyRelative("interactive").boolValue = parsed.Interactive;
                    element.FindPropertyRelative("requiredLanguageRule").objectReferenceValue = parsed.Rule;
                    element.FindPropertyRelative("pencilAlternativeText").stringValue =
                        parsed.PencilAlternative ?? string.Empty;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(document);

                int words = CountWords(Regex.Replace(body, @"\[\[[^|]+\|([^|]+)\|[^\]]+\]\]", "$1"));
                if (words < 90 || words > 140)
                    Debug.LogError($"Document '{seed.Title}' has {words} words; expected 90-140.", document);
                documents.Add(document);
            }
            return documents;
        }

        private static string BuildDocumentBody(DocumentSeed seed, int index)
        {
            string localCopy = Regex.Replace(seed.LocalCopy, @"\s+", " ").Trim();
            return localCopy + " " + PolicyParagraphs[index % PolicyParagraphs.Length];
        }

        private sealed class ParsedSegment
        {
            public string Text;
            public bool Interactive;
            public LanguageRuleDefinition Rule;
            public string PencilAlternative;
        }

        private static List<ParsedSegment> ParseSegments(
            string body,
            Dictionary<string, LanguageRuleDefinition> rules)
        {
            List<ParsedSegment> segments = new List<ParsedSegment>();
            Regex token = new Regex(@"\[\[([^|]+)\|([^|]+)\|([^\]]+)\]\]");
            int cursor = 0;
            foreach (Match match in token.Matches(body))
            {
                if (match.Index > cursor)
                {
                    segments.Add(new ParsedSegment
                    {
                        Text = body.Substring(cursor, match.Index - cursor),
                        Interactive = false
                    });
                }
                string key = match.Groups[1].Value;
                LanguageRuleDefinition rule = null;
                if (key != "decoy" && !rules.TryGetValue(key, out rule))
                    Debug.LogError($"Unknown Phase 13 Language Rule token '{key}'.");
                segments.Add(new ParsedSegment
                {
                    Text = match.Groups[2].Value,
                    Interactive = true,
                    Rule = rule,
                    PencilAlternative = match.Groups[3].Value
                });
                cursor = match.Index + match.Length;
            }
            if (cursor < body.Length)
            {
                segments.Add(new ParsedSegment
                {
                    Text = body.Substring(cursor),
                    Interactive = false
                });
            }
            return segments;
        }

        private static void ConfigureDirectives(
            Dictionary<string, LanguageRuleDefinition> rules,
            List<DocumentDefinition> documents)
        {
            foreach (KeyValuePair<string, string[]> pair in DirectiveRules)
            {
                DirectiveDefinition directive = AssetDatabase.LoadAssetAtPath<DirectiveDefinition>(
                    $"Assets/_Project/Data/Campaign/Directives/{pair.Key}.asset");
                if (directive == null)
                {
                    Debug.LogError($"Phase 13 could not find {pair.Key}.");
                    continue;
                }
                SerializedObject so = new SerializedObject(directive);
                SerializedProperty languageRules = so.FindProperty("languageRules");
                languageRules.arraySize = pair.Value.Length;
                for (int index = 0; index < pair.Value.Length; index++)
                    languageRules.GetArrayElementAtIndex(index).objectReferenceValue = rules[pair.Value[index]];
                SetObjectArray(so.FindProperty("compatibleDocuments"), documents);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(directive);
            }
        }

        private static void ConfigureCampaign(List<DocumentDefinition> documents)
        {
            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            if (campaign == null)
            {
                Debug.LogError("Phase 13 could not find the current Campaign.");
                return;
            }
            SerializedObject so = new SerializedObject(campaign);
            SetObjectArray(so.FindProperty("documents"), documents);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
        }

        private static void ConfigureDays()
        {
            MailMessageData story = BuildExpandedResponsibilitiesMail();
            for (int dayNumber = 1; dayNumber <= 7; dayNumber++)
            {
                string assetName = dayNumber == 1 ? "Test_Day" : $"Test_Day{dayNumber}";
                DayDefinition day = AssetDatabase.LoadAssetAtPath<DayDefinition>(
                    $"Assets/_Project/Data/Tests/{assetName}.asset");
                if (day == null)
                    continue;
                SerializedObject so = new SerializedObject(day);
                so.FindProperty("documentsToProcess").intValue = dayNumber < 3 ? 0 : 3;
                if (dayNumber == 3)
                    AddUniqueReference(so.FindProperty("startOfDayMail"), story);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(day);
            }
        }

        private static MailMessageData BuildExpandedResponsibilitiesMail()
        {
            MailMessageData mail = LoadOrCreate<MailMessageData>(ExpandedResponsibilitiesPath);
            SerializedObject so = new SerializedObject(mail);
            so.FindProperty("stableId").stringValue = "phase13_story_expanded_responsibilities";
            so.FindProperty("messageType").enumValueIndex = (int)MailMessageType.Story;
            so.FindProperty("sender").stringValue = "Personnel and Workforce Allocation Office";
            so.FindProperty("subject").stringValue = "EXPANDED RESPONSIBILITIES";
            so.FindProperty("openingText").stringValue = "To the Editorial Officer,";
            so.FindProperty("body").stringValue =
                "Recent staffing reductions within the Ministry have required the consolidation of several " +
                "editorial responsibilities.\n\nIn consideration of your performance during your initial " +
                "assignment, you have been selected to assume additional authority over externally prepared " +
                "newspaper material.\n\nBeginning today, documents submitted by approved publications must " +
                "be reviewed for compliance with current Ministry language policy before they are authorized " +
                "for printing.\n\nA new Documents application has been enabled on your workstation. All " +
                "assigned material must be processed before the end of the working day.";
            so.FindProperty("closingText").stringValue =
                "We trust that you will treat these expanded responsibilities as evidence of the Ministry's " +
                "confidence in your judgment.";
            so.FindProperty("footerText").stringValue =
                "PERSONNEL AND WORKFORCE ALLOCATION OFFICE\nMinistry of Truth\n" +
                "Ministry Internal Communication\n" +
                "Unauthorized disclosure is prohibited.";
            so.FindProperty("keepInArchive").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mail);
            return mail;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void SetObjectArray<T>(SerializedProperty property, IReadOnlyList<T> values)
            where T : UnityEngine.Object
        {
            property.arraySize = values.Count;
            for (int index = 0; index < values.Count; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
        }

        private static void AddUniqueReference(SerializedProperty array, UnityEngine.Object value)
        {
            for (int index = 0; index < array.arraySize; index++)
                if (array.GetArrayElementAtIndex(index).objectReferenceValue == value) return;
            int next = array.arraySize;
            array.InsertArrayElementAtIndex(next);
            array.GetArrayElementAtIndex(next).objectReferenceValue = value;
        }

        private static int CountWords(string text)
        {
            return Regex.Matches(text ?? string.Empty, @"\b[\w'-]+\b").Count;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static RuleSeed Replace(
            string key,
            string assetName,
            string designerName,
            string instruction,
            string notebook,
            string replacement)
        {
            return new RuleSeed
            {
                Key = key,
                AssetName = assetName,
                DesignerName = designerName,
                Type = LanguageRuleType.Replace,
                Instruction = instruction,
                Notebook = notebook,
                Replacement = replacement
            };
        }

        private static RuleSeed Redact(
            string key,
            string assetName,
            string designerName,
            string instruction,
            string notebook)
        {
            return new RuleSeed
            {
                Key = key,
                AssetName = assetName,
                DesignerName = designerName,
                Type = LanguageRuleType.Redact,
                Instruction = instruction,
                Notebook = notebook,
                Replacement = string.Empty
            };
        }

        private static DocumentSeed Seed(
            string assetName,
            string publication,
            string title,
            string metadata,
            string localCopy)
        {
            return new DocumentSeed
            {
                AssetName = assetName,
                Publication = publication,
                Title = title,
                Metadata = metadata,
                LocalCopy = localCopy
            };
        }
    }
}
#endif

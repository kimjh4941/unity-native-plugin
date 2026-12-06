# m2_link.rb <xcodeproj> <target> <embed 0|1> <xcframework names...>
# Adds the xcframeworks (in unity-native-plugin/Frameworks next to the project) to the target's link phase,
# and with embed=1 to an Embed Frameworks phase (CodeSignOnCopy, RemoveHeadersOnCopy), plus the search paths.
require 'xcodeproj'
path, target_name, embed, *names = ARGV
p = Xcodeproj::Project.open(path)
t = p.targets.find { |x| x.name == target_name } or abort "no target #{target_name}"
phase = nil
if embed == '1'
  phase = t.copy_files_build_phases.find { |ph| ph.symbol_dst_subfolder_spec == :frameworks } ||
          t.new_copy_files_build_phase('Embed Frameworks').tap { |ph| ph.symbol_dst_subfolder_spec = :frameworks }
end
names.each do |n|
  rel = "unity-native-plugin/Frameworks/#{n}"
  ref = p.files.find { |f| f.path == rel } || p.main_group.new_reference(rel).tap { |f| f.last_known_file_type = 'wrapper.xcframework'; f.source_tree = 'SOURCE_ROOT' }
  t.frameworks_build_phase.add_file_reference(ref, true)
  if phase
    bf = phase.add_file_reference(ref, true)
    bf.settings = { 'ATTRIBUTES' => %w[CodeSignOnCopy RemoveHeadersOnCopy] }
  end
end
t.build_configurations.each do |c|
  s = c.build_settings
  s['FRAMEWORK_SEARCH_PATHS'] = (Array(s['FRAMEWORK_SEARCH_PATHS'] || ['$(inherited)']) + ['$(PROJECT_DIR)/unity-native-plugin/Frameworks']).uniq
  if embed == '1'
    s['LD_RUNPATH_SEARCH_PATHS'] = (Array(s['LD_RUNPATH_SEARCH_PATHS'] || ['$(inherited)']) + ['@executable_path/../Frameworks']).uniq
  end
end
p.save
puts "linked #{names.join(', ')} into #{target_name} (embed=#{embed})"

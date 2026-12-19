<template>
	<UApp>
		<div class="flex h-dvh min-h-0 flex-col">
			<header class="flex min-h-16 shrink-0 flex-wrap items-center gap-2 border-b border-slate-200 px-5 py-2 lg:gap-4 lg:px-10 justify-between">
				<h1 class="font-semibold">Local assistant</h1>
				<nav class="flex flex-wrap gap-2" aria-label="Assistant pages">
					<UButton to="/" color="neutral" variant="ghost" active-class="bg-emerald-100" exact>Chat</UButton>
					<UButton to="/tts" color="neutral" variant="ghost" active-class="bg-emerald-100">Text to speech</UButton>
					<UButton to="/diagnostics" color="neutral" variant="ghost" active-class="bg-emerald-100">Diagnostics</UButton>
				</nav>
			</header>
			<NuxtPage />
		</div>
	</UApp>
</template>
